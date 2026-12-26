using DeckRelay.Core.Annotations;

namespace DeckRelay.Core.Navigation;

public enum PresenterAction
{
    Next,
    Previous,
    GotoSlide,
    Blackout,
    Resume,
    TimerSet,
    TimerPause,
    TimerResume,
    TimerReset,
    Draw,
    UndoDrawing,
    ClearDrawings,
}

public sealed record PresenterCommand(
    string RequestId,
    string SessionId,
    long ExpectedRevision,
    PresenterAction Action,
    string? SlideId = null,
    int? Minutes = null,
    Stroke? Stroke = null);

/// <summary>Outcome of a command. <paramref name="Error"/> is null only when the engine confirmed the result.</summary>
public sealed record CommandResult(string RequestId, long StateRevision, DomainError? Error)
{
    public bool Ok => Error is null;
}
