using System.Globalization;
using DeckRelay.Core.Adapters;

namespace DeckRelay.Mock;

/// <summary>
/// In-memory engine with synthetic content only. The public methods below the interface stand in
/// for the operator, the PC keyboard and engine faults.
/// </summary>
public sealed class MockPresentationAdapter : IPresentationAdapter
{
    private readonly Lock _lock = new();
    private SyntheticDeck? _deck;
    private int _currentIndex;
    private int _run;
    private int _contentVersion;
    private string? _unsupportedReason;
    private bool _notesSupported = true;
    private bool _blackoutSupported = true;
    private bool _pointerSupported = true;
    private bool _drawingSupported = true;
    private bool _blackedOut;

    public event Action? Changed;

    public bool IsSynthetic => true;

    /// <summary>When set, calls fail this way until cleared.</summary>
    public AdapterFailure? Fault { get; set; }

    public TimeSpan NavigationDelay { get; set; }

    /// <summary>Awaited before notes are returned, to reproduce late responses.</summary>
    public Func<Task>? BeforeNotesReturn { get; set; }

    /// <summary>Awaited before an image is returned.</summary>
    public Func<Task>? BeforePreviewReturn { get; set; }

    /// <summary>When true, commands are accepted but the show does not change.</summary>
    public bool IgnoreCommands { get; set; }

    public int NavigationCount { get; private set; }

    public int BlackoutCount { get; private set; }

    public int ExportCount { get; private set; }

    public Task<AdapterReading> ReadAsync(CancellationToken cancellationToken)
    {
        ThrowIfFaulted();
        lock (_lock)
        {
            if (_deck is null)
            {
                return Task.FromResult(AdapterReading.Waiting());
            }

            if (_unsupportedReason is not null)
            {
                return Task.FromResult(AdapterReading.Unsupported(_unsupportedReason, ShowKey));
            }

            return Task.FromResult(new AdapterReading
            {
                Status = AdapterStatus.Presenting,
                ShowKey = ShowKey,
                PresentationName = _deck.Name,
                Slides = _deck.Slides
                    .Select((slide, index) => new AdapterSlide(slide.SlideId, index + 1, slide.IsHidden, slide.Title))
                    .ToArray(),
                CurrentSlideId = _deck.Slides[_currentIndex].SlideId,
                IsBlackedOut = _blackedOut,
                ContentStamp = _contentVersion.ToString(CultureInfo.InvariantCulture),
                Capabilities = new AdapterCapabilities(true, true, _notesSupported, _blackoutSupported, _pointerSupported, _drawingSupported),
            });
        }
    }

    public async Task NavigateAsync(string showKey, int deckIndex, CancellationToken cancellationToken)
    {
        ThrowIfFaulted();
        if (NavigationDelay > TimeSpan.Zero)
        {
            await Task.Delay(NavigationDelay, cancellationToken);
        }

        lock (_lock)
        {
            var deck = RequireShow(showKey);
            if (deckIndex < 1 || deckIndex > deck.Slides.Count)
            {
                throw new AdapterException(AdapterFailure.SlideNotFound, "No such slide.");
            }

            NavigationCount++;
            if (!IgnoreCommands)
            {
                _currentIndex = deckIndex - 1;
            }
        }

        Changed?.Invoke();
    }

    public Task SetBlackoutAsync(string showKey, bool blackout, CancellationToken cancellationToken)
    {
        ThrowIfFaulted();
        lock (_lock)
        {
            RequireShow(showKey);
            BlackoutCount++;
            if (!IgnoreCommands)
            {
                _blackedOut = blackout;
            }
        }

        Changed?.Invoke();
        return Task.CompletedTask;
    }

    public async Task<PreviewImage> ExportPreviewAsync(string showKey, string slideId, int maxLongEdge, CancellationToken cancellationToken)
    {
        ThrowIfFaulted();
        SyntheticDeck deck;
        SyntheticSlide slide;
        lock (_lock)
        {
            deck = RequireShow(showKey);
            slide = RequireSlide(deck, slideId);
            ExportCount++;
        }

        if (BeforePreviewReturn is { } wait)
        {
            await wait();
        }

        var scale = Math.Min(1.0, (double)maxLongEdge / Math.Max(deck.Width, deck.Height));
        var png = SyntheticSlideRenderer.Render(slide.Id, (int)(deck.Width * scale), (int)(deck.Height * scale));
        return new PreviewImage(png, "image/png");
    }

    public async Task<string> GetNotesAsync(string showKey, string slideId, CancellationToken cancellationToken)
    {
        ThrowIfFaulted();
        string notes;
        lock (_lock)
        {
            notes = RequireSlide(RequireShow(showKey), slideId).Notes;
        }

        if (BeforeNotesReturn is { } wait)
        {
            await wait();
        }

        return notes;
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    public void StartShow(SyntheticDeck deck, int deckIndex = 1) => Mutate(() =>
    {
        _deck = deck;
        _currentIndex = deckIndex - 1;
        _unsupportedReason = null;
        _contentVersion = 0;
        _blackedOut = false;
        _run++;
    });

    public void EndShow() => Mutate(() => _deck = null);

    /// <summary>Moves the show as the PC keyboard would, including onto hidden slides. Ends a blackout.</summary>
    public void NavigateExternally(int deckIndex) => Mutate(() =>
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(deckIndex, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(deckIndex, _deck?.Slides.Count ?? 0);
        _currentIndex = deckIndex - 1;
        _blackedOut = false;
    });

    /// <summary>Changes the screen as the B key on the PC would.</summary>
    public void SetBlackoutExternally(bool blackout) => Mutate(() => _blackedOut = blackout);

    public void SetDrawingSupported(bool supported) => Mutate(() => _drawingSupported = supported);

    public void SetPointerSupported(bool supported) => Mutate(() => _pointerSupported = supported);

    public void SetBlackoutSupported(bool supported) => Mutate(() => _blackoutSupported = supported);

    public void MarkUnsupported(string? reason) => Mutate(() => _unsupportedReason = reason);

    /// <summary>Edits the running deck in place; the current slide stays at its deck index.</summary>
    public void EditDeck(Func<SyntheticDeck, SyntheticDeck> edit) => Mutate(() =>
    {
        _deck = edit(_deck ?? throw new InvalidOperationException("No show is running."));
        _currentIndex = Math.Min(_currentIndex, _deck.Slides.Count - 1);
    });

    public void ChangeContent() => Mutate(() => _contentVersion++);

    public void SetNotesSupported(bool supported) => Mutate(() => _notesSupported = supported);

    private string ShowKey => $"mock-{_run}";

    private void Mutate(Action change)
    {
        lock (_lock)
        {
            change();
        }

        Changed?.Invoke();
    }

    private void ThrowIfFaulted()
    {
        if (Fault is { } fault)
        {
            throw new AdapterException(fault, "Simulated engine fault.");
        }
    }

    private SyntheticDeck RequireShow(string showKey) => _deck is { } deck && showKey == ShowKey
        ? deck
        : throw new AdapterException(AdapterFailure.Disconnected, "The show has ended.");

    private static SyntheticSlide RequireSlide(SyntheticDeck deck, string slideId) =>
        deck.Slides.FirstOrDefault(slide => slide.SlideId == slideId)
        ?? throw new AdapterException(AdapterFailure.SlideNotFound, "No such slide.");
}
