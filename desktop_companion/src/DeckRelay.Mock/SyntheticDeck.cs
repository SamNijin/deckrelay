namespace DeckRelay.Mock;

public sealed record SyntheticSlide(int Id, string? Title, string Notes = "", bool IsHidden = false)
{
    public string SlideId => $"slide-{Id}";
}

public sealed record SyntheticDeck(string Name, int Width, int Height, IReadOnlyList<SyntheticSlide> Slides)
{
    /// <summary>
    /// 20 slides with 4 and 11 hidden, blank notes on slide 2 and multi-paragraph notes elsewhere.
    /// </summary>
    public static SyntheticDeck Widescreen { get; } = Create("[MOCK] Widescreen demo", 1280, 720, 20, 4, 11);

    public static SyntheticDeck Standard { get; } = Create("[MOCK] Standard 4:3 demo", 960, 720, 6);

    public static SyntheticDeck Create(string name, int width, int height, int count, params int[] hidden) => new(
        name,
        width,
        height,
        Enumerable.Range(1, count)
            .Select(id => new SyntheticSlide(
                id,
                id == 3 ? null : $"Synthetic slide {id}",
                id == 2 ? "" : $"Synthetic notes for slide {id}.\nSecond paragraph for slide {id}.",
                hidden.Contains(id)))
            .ToArray());
}
