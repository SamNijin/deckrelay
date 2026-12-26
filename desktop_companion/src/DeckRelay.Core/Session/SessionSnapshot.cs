using DeckRelay.Core.Adapters;
using DeckRelay.Core.Annotations;
using DeckRelay.Core.Navigation;
using DeckRelay.Core.Timer;

namespace DeckRelay.Core.Session;

public enum SessionStatus
{
    Waiting,
    Presenting,
    Unsupported,
    Unavailable,
}

/// <summary>
/// Immutable confirmed state. Session fields are populated only while <see cref="Status"/> is
/// <see cref="SessionStatus.Presenting"/>.
/// </summary>
public sealed record SessionSnapshot
{
    public required long Revision { get; init; }

    public required SessionStatus Status { get; init; }

    public string? SessionId { get; init; }

    public int DeckRevision { get; init; }

    public string? PresentationName { get; init; }

    public SlideMap Slides { get; init; } = SlideMap.Empty;

    public EligibleSlide? Current { get; init; }

    public EligibleSlide? Previous => Current is null ? null : Slides.Before(Current);

    public EligibleSlide? Next => Current is null ? null : Slides.After(Current);

    public bool IsBlackedOut { get; init; }

    /// <summary>Null when nothing is drawn on the current slide.</summary>
    public SlideDrawings? Drawings { get; init; }

    /// <summary>Host only; see <see cref="AdapterReading.SlideArea"/>.</summary>
    public ScreenArea? SlideArea { get; init; }

    public TimerAnchor? Timer { get; init; }

    public SharedTimer? SharedTimer { get; init; }

    public AdapterCapabilities Capabilities { get; init; } = AdapterCapabilities.None;

    public bool SpeakerNotesEnabled { get; init; }

    public string? Reason { get; init; }
}
