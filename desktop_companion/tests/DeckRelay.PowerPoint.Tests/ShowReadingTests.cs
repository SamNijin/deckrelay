using DeckRelay.Core.Adapters;
using DeckRelay.PowerPoint.Com;
using DeckRelay.PowerPoint.Session;

namespace DeckRelay.PowerPoint.Tests;

/// <summary>Reads a running show from a stand-in with PowerPoint's member names.</summary>
public class ShowReadingTests
{
    [Fact]
    public void A_running_show_is_read()
    {
        var reading = Read(new ShowWindow());
        Assert.Equal((AdapterStatus.Presenting, "Deck.pptx", "slide-257"), (reading.Status, reading.PresentationName, reading.CurrentSlideId));
        Assert.Equal(["Title 1", "Title 2", "Title 3"], reading.Slides.Select(slide => slide.Title));
        Assert.Equal([false, false, true], reading.Slides.Select(slide => slide.IsHidden));
    }

    [Fact]
    public void BUG_0002_A_show_window_without_a_handle_is_still_read() =>
        Assert.Equal(AdapterStatus.Presenting, Read(new ShowWindowWithoutHandle()).Status);

    [Fact]
    public void BUG_0002_A_title_that_cannot_be_read_does_not_hide_the_show()
    {
        var reading = Read(new ShowWindow { Presentation = { UnreadableTitle = 2 } });
        Assert.Equal(AdapterStatus.Presenting, reading.Status);
        Assert.Equal(["Title 1", null, "Title 3"], reading.Slides.Select(slide => slide.Title));
    }

    private static AdapterReading Read(object window) =>
        new PowerPointSession(() => { }, TimeProvider.System, false, false, new Running(window)).Read();

    private sealed class Running(object window) : IRunningPowerPoint
    {
        public bool IsInstalled => true;

        public bool HasWindow => true;

        public object? Connect() => new ShowApplication(new ShowWindows([window]));
    }
}

// Public, because late-bound calls from the adapter can only reach public members.
public sealed record ShowApplication(ShowWindows SlideShowWindows);

public sealed class ShowWindows(object[] windows)
{
    public int Count => windows.Length;

    public object this[int index] => windows[index - 1];
}

public class ShowWindowWithoutHandle
{
    public ShowPresentation Presentation { get; } = new();

    public ShowView View => new(1, 0, new ShowSlide(Presentation, 2));
}

public sealed class ShowWindow : ShowWindowWithoutHandle
{
    public int HWND { get; } = 4242;
}

public sealed record ShowView(int State, int IsNamedShow, ShowSlide Slide);

public sealed record ShowSettings(int ShowType, int RangeType);

public sealed class ShowPresentation
{
    public int UnreadableTitle { get; set; }

    public string Name { get; } = "Deck.pptx";

    public string FullName { get; } = "Deck.pptx";

    public ShowSettings SlideShowSettings { get; } = new(1, 1);

    public ShowSlides Slides => new(this);
}

public sealed class ShowSlides(ShowPresentation presentation)
{
    public int Count { get; } = 3;

    public ShowSlide this[int index] => new(presentation, index);
}

public sealed class ShowSlide(ShowPresentation presentation, int index)
{
    public int SlideID => 255 + index;

    public ShowTransition SlideShowTransition => new(index == 3 ? -1 : 0);

    public ShowShapes Shapes => new(new ShowTitle(presentation.UnreadableTitle == index, $"Title {index}"));
}

public sealed record ShowTransition(int Hidden);

public sealed record ShowShapes(ShowTitle Title)
{
    public int HasTitle { get; } = -1;
}

public sealed class ShowTitle(bool unreadable, string text)
{
    public ShowFrame TextFrame => unreadable ? throw new NotImplementedException() : new ShowFrame(new ShowRange(text));
}

public sealed record ShowFrame(ShowRange TextRange);

public sealed record ShowRange(string Text);
