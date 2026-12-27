using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;

namespace DeckRelay.PowerPoint.Com;

/// <summary>
/// The part of PowerPoint's EApplication event interface used here. PowerPoint calls it by dispatch
/// ID; events that are not listed are answered with "member not found", which it ignores.
/// </summary>
[ComVisible(true)]
[Guid(InterfaceId)]
[InterfaceType(ComInterfaceType.InterfaceIsIDispatch)]
public interface IPowerPointApplicationEvents
{
    internal const string InterfaceId = "914934C2-5A91-11CF-8700-00AA0060263B";

    [DispId(2011)]
    void SlideShowBegin(object window);

    [DispId(2013)]
    void SlideShowNextSlide(object window);

    [DispId(2014)]
    void SlideShowEnd(object presentation);
}

/// <summary>
/// Turns slideshow events into refresh hints. Subscription is optional: polling finds every change
/// without it, only later. The base class makes COM deliver events on the thread that subscribed;
/// without it they arrive on other threads, in the middle of a read.
/// </summary>
[ComVisible(true)]
[ClassInterface(ClassInterfaceType.None)]
public sealed class ApplicationEvents : StandardOleMarshalObject, IPowerPointApplicationEvents
{
    private readonly Action _changed;
    private readonly Action _ended;
    private IConnectionPoint? _point;
    private int _cookie;

    private ApplicationEvents(Action changed, Action ended)
    {
        _changed = changed;
        _ended = ended;
    }

    public void SlideShowBegin(object window) => Handle(window, _changed);

    public void SlideShowNextSlide(object window) => Handle(window, _changed);

    public void SlideShowEnd(object presentation)
    {
        _ended();
        Handle(presentation, _changed);
    }

    internal static ApplicationEvents? TrySubscribe(object application, Action changed, Action ended)
    {
        var events = new ApplicationEvents(changed, ended);
        try
        {
            var id = new Guid(IPowerPointApplicationEvents.InterfaceId);
            ((IConnectionPointContainer)application).FindConnectionPoint(ref id, out var point);
            if (point is null)
            {
                return null;
            }

            point.Advise(events, out var cookie);
            events._cookie = cookie;
            events._point = point;
            return events;
        }
        catch (Exception exception) when (exception is COMException or InvalidCastException)
        {
            return null;
        }
    }

    internal void Unsubscribe()
    {
        if (_point is null)
        {
            return;
        }

        try
        {
            _point.Unadvise(_cookie);
        }
        catch (COMException)
        {
            // PowerPoint has already closed.
        }

        Marshal.ReleaseComObject(_point);
        _point = null;
    }

    private static void Handle(object argument, Action action)
    {
        action();
        if (Marshal.IsComObject(argument))
        {
            Marshal.ReleaseComObject(argument);
        }
    }
}
