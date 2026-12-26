using DeckRelay.Core.Pointer;

namespace DeckRelay.Core.Annotations;

public enum StrokeColor
{
    Red,
    Blue,
    Green,
    Yellow,
}

public enum StrokeWidth
{
    Thin,
    Thick,
}

/// <summary>One line drawn above the slide. Points are shares of the slide's size.</summary>
public sealed record Stroke(StrokeColor Color, StrokeWidth Width, IReadOnlyList<SlidePoint> Points)
{
    public const int MaxPoints = 200;

    public bool IsValid => Points.Count is >= 1 and <= MaxPoints
        && Enum.IsDefined(Color)
        && Enum.IsDefined(Width)
        && Points.All(point => point.IsOnSlide);
}

/// <summary>
/// The strokes on one slide by one client. Kept in memory only, and never for longer than that
/// slide is showing and that client is the connected presenter.
/// </summary>
public sealed record SlideDrawings(string SlideId, string ClientId, IReadOnlyList<Stroke> Strokes)
{
    public const int MaxStrokes = 50;
}
