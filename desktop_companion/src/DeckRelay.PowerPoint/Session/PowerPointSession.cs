using System.Runtime.InteropServices;
using DeckRelay.Core.Adapters;
using DeckRelay.PowerPoint.Com;
using Microsoft.CSharp.RuntimeBinder;

namespace DeckRelay.PowerPoint.Session;

/// <summary>
/// Finds the running slideshow. Every member runs on the dispatcher thread. A reference to
/// PowerPoint is held only while PowerPoint has a window. Connecting earlier can end a PowerPoint
/// that is still starting, and holding on longer would keep a closed one alive.
/// </summary>
internal sealed class PowerPointSession(
    Action changed, TimeProvider time, bool laserPointer, bool drawing, IRunningPowerPoint powerPoint)
{
    private const int True = -1;

    /// <summary>Reading a whole deck takes several calls per slide, so it is not done on every poll.</summary>
    private static readonly TimeSpan DeckRefreshInterval = TimeSpan.FromSeconds(5);

    private readonly AdapterCapabilities _capabilities =
        new(Navigate: true, Preview: true, SpeakerNotes: true, Blackout: true, LaserPointer: laserPointer, Drawing: drawing);

    private object? _application;
    private ApplicationEvents? _events;
    private int _generation;
    private AdapterSlide[] _deck = [];
    private string? _deckShowKey;
    private long _deckReadAt;

    public AdapterReading Read()
    {
        try
        {
            using var scope = new ComScope();
            if (Attach(out var unavailable) is not { } application)
            {
                return AdapterReading.Unavailable(unavailable);
            }

            var windows = scope.Use(((dynamic)application).SlideShowWindows);
            var count = (int)windows.Count;
            if (count == 0)
            {
                ForgetShow();
                return AdapterReading.Waiting();
            }

            return count > 1 ? AdapterReading.Unsupported(ShowRules.MultipleShows) : ReadShow(scope, windows);
        }
        catch (COMException exception) when (OfficeCall.Classify(exception.HResult) == AdapterFailure.Disconnected)
        {
            Detach();
            return AdapterReading.Unavailable("presentation_app_not_running");
        }
    }

    /// <summary>Runs an operation on the show identified by <paramref name="showKey"/>.</summary>
    public T WithShow<T>(string showKey, Func<ComScope, dynamic, dynamic, T> operation)
    {
        using var scope = new ComScope();
        if (_application is null)
        {
            throw Ended();
        }

        var windows = scope.Use(((dynamic)_application).SlideShowWindows);
        if ((int)windows.Count != 1)
        {
            throw Ended();
        }

        var window = scope.Use(windows[1]);
        var presentation = scope.Use(window.Presentation);
        if (ShowKey(window, presentation) != showKey)
        {
            throw Ended();
        }

        return operation(scope, window, presentation);
    }

    public void Detach()
    {
        _events?.Unsubscribe();
        _events = null;
        ForgetShow();
        if (_application is { } application)
        {
            _application = null;
            if (Marshal.IsComObject(application))
            {
                Marshal.ReleaseComObject(application);
            }
        }
    }

    /// <summary>The next show is a new one, even if it reuses the file and the window handle.</summary>
    private void ForgetShow()
    {
        if (_deckShowKey is not null)
        {
            _deck = [];
            _deckShowKey = null;
            _generation++;
        }
    }

    private AdapterReading ReadShow(ComScope scope, dynamic windows)
    {
        var window = scope.Use(windows[1]);
        var presentation = scope.Use(window.Presentation);
        var view = scope.Use(window.View);
        var settings = scope.Use(presentation.SlideShowSettings);
        string showKey = ShowKey(window, presentation);
        var facts = new ShowFacts(
            (int)view.State, (int)settings.ShowType, (int)settings.RangeType, (int)view.IsNamedShow == True);
        if (ShowRules.UnsupportedReason(facts) is { } reason)
        {
            return AdapterReading.Unsupported(reason, showKey);
        }

        var slide = scope.Use(view.Slide);
        var currentId = SlideIds.Format((int)slide.SlideID);
        RefreshDeck(scope, presentation, showKey, currentId);
        ScreenArea? area = _capabilities.LaserPointer || _capabilities.Drawing ? ReadArea(scope, window, presentation) : null;
        return new AdapterReading
        {
            Status = AdapterStatus.Presenting,
            ShowKey = showKey,
            PresentationName = (string)presentation.Name,
            Slides = _deck,
            CurrentSlideId = currentId,
            IsBlackedOut = facts.ViewState == ShowRules.StateBlackScreen,
            SlideArea = area,
            Capabilities = _capabilities with
            {
                LaserPointer = _capabilities.LaserPointer && area is not null,
                Drawing = _capabilities.Drawing && area is not null,
            },
        };
    }

    private static ScreenArea? ReadArea(ComScope scope, dynamic window, dynamic presentation)
    {
        long handle = WindowHandle(window);
        if (handle == 0)
        {
            return null;
        }

        var page = scope.Use(presentation.PageSetup);
        return SlideAreaReader.Read(new IntPtr(handle), (float)page.SlideWidth, (float)page.SlideHeight);
    }

    private void RefreshDeck(ComScope scope, dynamic presentation, string showKey, string currentId)
    {
        var slides = scope.Use(presentation.Slides);
        var count = (int)slides.Count;
        if (_deckShowKey == showKey
            && _deck.Length == count
            && time.GetElapsedTime(_deckReadAt) < DeckRefreshInterval
            && _deck.Any(slide => slide.SlideId == currentId))
        {
            return;
        }

        var deck = new List<AdapterSlide>(count);
        for (var index = 1; index <= count; index++)
        {
            using var slideScope = new ComScope();
            var slide = slideScope.Use(slides[index]);
            var transition = slideScope.Use(slide.SlideShowTransition);
            deck.Add(new AdapterSlide(
                SlideIds.Format((int)slide.SlideID), index, (int)transition.Hidden == True, ReadTitle(slideScope, slide)));
        }

        _deck = [.. deck];
        _deckShowKey = showKey;
        _deckReadAt = time.GetTimestamp();
    }

    /// <summary>A title only helps the reader, so one that cannot be read must not hide the slideshow.</summary>
    private static string? ReadTitle(ComScope scope, dynamic slide)
    {
        try
        {
            return ReadTitleText(scope, slide);
        }
        catch (Exception exception) when (IsMissing(exception))
        {
            return null;
        }
    }

    private static string? ReadTitleText(ComScope scope, dynamic slide)
    {
        var shapes = scope.Use(slide.Shapes);
        if ((int)shapes.HasTitle != True)
        {
            return null;
        }

        var title = scope.Use(shapes.Title);
        var frame = scope.Use(title.TextFrame);
        var range = scope.Use(frame.TextRange);
        var text = ((string)range.Text).ReplaceLineEndings(" ").Replace('\v', ' ').Trim();
        return text.Length == 0 ? null : text;
    }

    /// <summary>The generation separates two runs of the same file that reuse a window handle.</summary>
    private string ShowKey(dynamic window, dynamic presentation) =>
        $"{_generation}:{WindowHandle(window)}:{(string)presentation.FullName}";

    /// <summary>The handle, or 0 when this PowerPoint does not offer it. Controlling a show works without it.</summary>
    private static long WindowHandle(dynamic window)
    {
        try
        {
            return (long)window.HWND;
        }
        catch (Exception exception) when (IsMissing(exception))
        {
            return 0;
        }
    }

    /// <summary>PowerPoint answered, but has no such value. Busy and closed are handled by the callers.</summary>
    private static bool IsMissing(Exception exception) => exception switch
    {
        COMException error => OfficeCall.Classify(error.HResult) == AdapterFailure.Failed,
        RuntimeBinderException or MissingMemberException or ArgumentException or NotImplementedException => true,
        _ => false,
    };

    private object? Attach(out string unavailable)
    {
        unavailable = "";
        if (!powerPoint.HasWindow)
        {
            Detach();
            unavailable = powerPoint.IsInstalled ? "presentation_app_not_running" : "presentation_app_not_installed";
            return null;
        }

        if (_application is not null)
        {
            return _application;
        }

        if (powerPoint.Connect() is not { } application)
        {
            unavailable = "presentation_app_not_connected";
            return null;
        }

        _application = application;
        _events = ApplicationEvents.TrySubscribe(application, changed, () => _generation++);
        return application;
    }

    private static AdapterException Ended() => new(AdapterFailure.Disconnected, "The show has ended.");
}
