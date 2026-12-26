namespace DeckRelay.Core.Timer;

public enum TimerAnchorKind
{
    /// <summary>The host saw the show begin.</summary>
    ShowBegin,

    /// <summary>The show was already running; elapsed time counts from attachment.</summary>
    AttachedToExistingShow,
}

public sealed record TimerAnchor(DateTimeOffset StartedAt, TimerAnchorKind Kind);
