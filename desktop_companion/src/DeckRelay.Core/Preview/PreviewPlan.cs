using DeckRelay.Core.Navigation;

namespace DeckRelay.Core.Preview;

/// <summary>The order in which images are prepared before anyone asks for them.</summary>
internal static class PreviewPlan
{
    /// <summary>The current slide, the next one, the previous one, then further ahead.</summary>
    public static IEnumerable<EligibleSlide> Nearby(IReadOnlyList<EligibleSlide> slides, EligibleSlide current, int ahead)
    {
        var position = current.Order - 1;
        return new[] { position, position + 1, position - 1 }
            .Concat(Enumerable.Range(position + 2, Math.Max(0, ahead - 1)))
            .Where(index => index >= 0 && index < slides.Count)
            .Select(index => slides[index]);
    }

    /// <summary>Everything after the current slide, then everything before it, nearest first.</summary>
    public static IEnumerable<EligibleSlide> Deck(IReadOnlyList<EligibleSlide> slides, EligibleSlide current) =>
        slides.Skip(current.Order).Concat(slides.Take(current.Order).Reverse());
}
