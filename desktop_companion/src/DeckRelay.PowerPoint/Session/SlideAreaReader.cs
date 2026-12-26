using DeckRelay.Core.Adapters;
using DeckRelay.PowerPoint.Com;

namespace DeckRelay.PowerPoint.Session;

/// <summary>Finds where the slide is on the screen, without the black bars around it.</summary>
internal static class SlideAreaReader
{
    /// <summary>Returns null when the slideshow window cannot be located or is minimized.</summary>
    public static ScreenArea? Read(IntPtr window, float slideWidth, float slideHeight)
    {
        var origin = default(NativeMethods.Point);
        return !NativeMethods.IsIconic(window)
            && NativeMethods.GetClientRect(window, out var client)
            && NativeMethods.ClientToScreen(window, ref origin)
                ? Fit(new ScreenArea(origin.X, origin.Y, client.Right, client.Bottom), slideWidth, slideHeight)
                : null;
    }

    /// <summary>The largest centered area with the slide's proportions.</summary>
    public static ScreenArea? Fit(ScreenArea window, float slideWidth, float slideHeight)
    {
        if (window.Width <= 0 || window.Height <= 0 || slideWidth <= 0 || slideHeight <= 0)
        {
            return null;
        }

        var scale = Math.Min(window.Width / (double)slideWidth, window.Height / (double)slideHeight);
        var width = (int)Math.Round(slideWidth * scale);
        var height = (int)Math.Round(slideHeight * scale);
        return new ScreenArea(window.X + ((window.Width - width) / 2), window.Y + ((window.Height - height) / 2), width, height);
    }
}
