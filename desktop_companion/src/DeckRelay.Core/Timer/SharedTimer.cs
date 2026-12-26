namespace DeckRelay.Core.Timer;

/// <summary>
/// The one clock all devices show for a session. It starts with the timer anchor and stores no
/// running value: readers derive the elapsed time from the host's current time.
/// </summary>
public sealed record SharedTimer
{
    public const int MaxMinutes = 600;

    /// <summary>Null while paused.</summary>
    public DateTimeOffset? RunningSince { get; private init; }

    /// <summary>Time collected before <see cref="RunningSince"/>.</summary>
    public TimeSpan Collected { get; private init; }

    /// <summary>Planned length, or null when none is set.</summary>
    public int? Minutes { get; init; }

    /// <summary>The presenter reset it, so it no longer counts from the timer anchor.</summary>
    public bool WasReset { get; private init; }

    public bool IsRunning => RunningSince is not null;

    public static SharedTimer StartAt(DateTimeOffset startedAt) => new() { RunningSince = startedAt };

    /// <summary>Never negative, even if the computer's clock was set back.</summary>
    public TimeSpan ElapsedAt(DateTimeOffset now)
    {
        var elapsed = Collected + (RunningSince is { } since ? now - since : TimeSpan.Zero);
        return elapsed < TimeSpan.Zero ? TimeSpan.Zero : elapsed;
    }

    public SharedTimer Pause(DateTimeOffset now) => IsRunning ? this with { Collected = ElapsedAt(now), RunningSince = null } : this;

    public SharedTimer Resume(DateTimeOffset now) => IsRunning ? this : this with { RunningSince = now };

    /// <summary>Back to zero. A running timer keeps running and a paused one stays paused.</summary>
    public SharedTimer Reset(DateTimeOffset now) =>
        this with { Collected = TimeSpan.Zero, RunningSince = IsRunning ? now : null, WasReset = true };
}
