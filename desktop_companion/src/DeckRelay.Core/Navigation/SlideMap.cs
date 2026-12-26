using DeckRelay.Core.Adapters;

namespace DeckRelay.Core.Navigation;

/// <summary>A slide the presenter can reach. <paramref name="Order"/> is one-based among eligible slides.</summary>
public sealed record EligibleSlide(string SlideId, int DeckIndex, int Order, string? Title);

/// <summary>Ordered non-hidden slides of one deck revision.</summary>
public sealed class SlideMap
{
    private readonly Dictionary<string, EligibleSlide> _byId;

    private SlideMap(IReadOnlyList<EligibleSlide> slides)
    {
        Slides = slides;
        _byId = slides.ToDictionary(slide => slide.SlideId, StringComparer.Ordinal);
    }

    public static SlideMap Empty { get; } = new([]);

    public IReadOnlyList<EligibleSlide> Slides { get; }

    public static SlideMap From(IEnumerable<AdapterSlide> deck) => new(
        deck.Where(slide => !slide.IsHidden)
            .OrderBy(slide => slide.DeckIndex)
            .Select((slide, index) => new EligibleSlide(slide.SlideId, slide.DeckIndex, index + 1, slide.Title))
            .ToArray());

    public EligibleSlide? Find(string? slideId) =>
        slideId is not null && _byId.TryGetValue(slideId, out var slide) ? slide : null;

    public EligibleSlide? Before(EligibleSlide slide) => slide.Order > 1 ? Slides[slide.Order - 2] : null;

    public EligibleSlide? After(EligibleSlide slide) => slide.Order < Slides.Count ? Slides[slide.Order] : null;
}
