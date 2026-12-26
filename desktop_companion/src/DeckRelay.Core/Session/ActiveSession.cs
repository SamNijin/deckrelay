using DeckRelay.Core.Adapters;
using DeckRelay.Core.Annotations;
using DeckRelay.Core.Navigation;
using DeckRelay.Core.Timer;

namespace DeckRelay.Core.Session;

/// <summary>
/// Host-side record of one running show. It outlives brief unsupported or busy periods of the same
/// show, so returning from a hidden slide keeps the session, timer and notes choice.
/// </summary>
internal sealed record ActiveSession
{
    public required string SessionId { get; init; }

    public required string ShowKey { get; init; }

    public required TimerAnchor Timer { get; init; }

    public required SharedTimer SharedTimer { get; init; }

    public required int DeckRevision { get; init; }

    public required IReadOnlyList<AdapterSlide> Deck { get; init; }

    public required string ContentStamp { get; init; }

    public required SlideMap Slides { get; init; }

    public bool NotesShared { get; init; }

    /// <summary>Null when nothing is drawn.</summary>
    public SlideDrawings? Drawings { get; init; }

    public static ActiveSession Begin(AdapterReading reading, TimerAnchor timer) => new()
    {
        SessionId = "s-" + Guid.NewGuid().ToString("N"),
        ShowKey = reading.ShowKey!,
        Timer = timer,
        SharedTimer = SharedTimer.StartAt(timer.StartedAt),
        DeckRevision = 1,
        Deck = reading.Slides,
        ContentStamp = reading.ContentStamp,
        Slides = SlideMap.From(reading.Slides),
    };

    /// <summary>Returns this instance when the deck is unchanged, otherwise the next deck revision.</summary>
    public ActiveSession WithDeck(AdapterReading reading) =>
        ContentStamp == reading.ContentStamp && Deck.SequenceEqual(reading.Slides)
            ? this
            : this with
            {
                DeckRevision = DeckRevision + 1,
                Deck = reading.Slides,
                ContentStamp = reading.ContentStamp,
                Slides = SlideMap.From(reading.Slides),
            };
}
