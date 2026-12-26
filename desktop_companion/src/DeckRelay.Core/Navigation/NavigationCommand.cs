namespace DeckRelay.Core.Navigation;

public enum NavigationAction
{
    Next,
    Previous,
    GotoSlide,
}

public sealed record NavigationCommand(
    string RequestId,
    string SessionId,
    long ExpectedRevision,
    NavigationAction Action,
    string? SlideId = null);

/// <summary>Outcome of a command. <paramref name="Error"/> is null only when the engine confirmed the slide.</summary>
public sealed record CommandResult(string RequestId, long StateRevision, DomainError? Error)
{
    public bool Ok => Error is null;
}
