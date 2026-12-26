namespace DeckRelay.Core.Session;

public sealed record CoordinatorOptions
{
    /// <summary>Polling supplements adapter hints, so external changes appear even if an event is lost.</summary>
    public TimeSpan PollInterval { get; init; } = TimeSpan.FromMilliseconds(400);

    /// <summary>Limit for one adapter call.</summary>
    public TimeSpan AdapterTimeout { get; init; } = TimeSpan.FromSeconds(5);

    /// <summary>How long to wait for the engine to show the requested slide.</summary>
    public TimeSpan ConfirmationTimeout { get; init; } = TimeSpan.FromSeconds(2);

    public TimeSpan ConfirmationInterval { get; init; } = TimeSpan.FromMilliseconds(40);

    /// <summary>Consecutive failed reads tolerated before the session is reported unavailable.</summary>
    public int ToleratedReadFailures { get; init; } = 3;

    public int CommandHistoryCapacity { get; init; } = 256;
}
