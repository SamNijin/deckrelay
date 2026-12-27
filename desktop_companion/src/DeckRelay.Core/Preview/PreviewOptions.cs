namespace DeckRelay.Core.Preview;

public sealed record PreviewOptions
{
    /// <summary>Slides after the current one that are prepared at once.</summary>
    public int SlidesAhead { get; init; } = 3;

    /// <summary>The rest of the deck waits this long after a slide change, so it does not disturb the presenter.</summary>
    public TimeSpan QuietTime { get; init; } = TimeSpan.FromSeconds(2);

    /// <summary>Shortest pause between two images for the rest of the deck. Slow slides get a longer one.</summary>
    public TimeSpan MinimumPause { get; init; } = TimeSpan.FromMilliseconds(250);

    /// <summary>The rest of the deck is prepared up to this size, so it never pushes out images in use.</summary>
    public long DeckBudgetBytes { get; init; } = 48 * 1024 * 1024;

    public TimeSpan ExportTimeout { get; init; } = TimeSpan.FromSeconds(15);

    /// <summary>Makes a finished image smaller. Runs outside PowerPoint and may return the same image.</summary>
    public Func<Adapters.PreviewImage, Adapters.PreviewImage> Compact { get; init; } = image => image;
}
