namespace DeckRelay.Core.Adapters;

/// <summary>
/// Boundary to a presentation engine. Implementations own every engine-specific type, serialize
/// their own engine access, and never report success they have not observed.
/// </summary>
public interface IPresentationAdapter : IAsyncDisposable
{
    /// <summary>True when content is synthetic. Hosts must label such sessions.</summary>
    bool IsSynthetic { get; }

    /// <summary>A hint that something may have changed. Consumers must re-read; it carries no state.</summary>
    event Action? Changed;

    Task<AdapterReading> ReadAsync(CancellationToken cancellationToken);

    /// <summary>Moves the show to a one-based deck index. Completion does not prove the move; re-read.</summary>
    Task NavigateAsync(string showKey, int deckIndex, CancellationToken cancellationToken);

    /// <summary>Shows a black screen or the slide again. Completion does not prove the change; re-read.</summary>
    Task SetBlackoutAsync(string showKey, bool blackout, CancellationToken cancellationToken);

    Task<PreviewImage> ExportPreviewAsync(string showKey, string slideId, int maxLongEdge, CancellationToken cancellationToken);

    /// <summary>Returns plain-text notes; an empty string means the slide has none.</summary>
    Task<string> GetNotesAsync(string showKey, string slideId, CancellationToken cancellationToken);
}

public sealed record AdapterCapabilities(bool Navigate, bool Preview, bool SpeakerNotes, bool Blackout, bool LaserPointer, bool Drawing)
{
    public static AdapterCapabilities None { get; } = new(false, false, false, false, false, false);
}

/// <summary>An area in physical screen pixels.</summary>
public sealed record ScreenArea(int X, int Y, int Width, int Height);

public enum AdapterStatus
{
    /// <summary>The engine is not running or cannot be reached.</summary>
    Unavailable,

    /// <summary>The engine is reachable and definitely has no running show.</summary>
    Waiting,
    Presenting,

    /// <summary>A show is running but cannot be controlled safely.</summary>
    Unsupported,
}

public sealed record AdapterSlide(string SlideId, int DeckIndex, bool IsHidden, string? Title);

/// <summary>One observation of the engine.</summary>
public sealed record AdapterReading
{
    public required AdapterStatus Status { get; init; }

    /// <summary>
    /// Identity of the running show, internal to the host and never sent to clients. Must differ
    /// between two runs of the same file. Optional for unsupported shows; null otherwise.
    /// </summary>
    public string? ShowKey { get; init; }

    public string? PresentationName { get; init; }

    /// <summary>All slides in deck order, hidden ones included.</summary>
    public IReadOnlyList<AdapterSlide> Slides { get; init; } = [];

    public string? CurrentSlideId { get; init; }

    /// <summary>True while the audience sees a black screen instead of the current slide.</summary>
    public bool IsBlackedOut { get; init; }

    /// <summary>Where the audience's slide is, for drawing above it. Null when unknown. Never sent to clients.</summary>
    public ScreenArea? SlideArea { get; init; }

    /// <summary>Changes when slide content changes without a structural change.</summary>
    public string ContentStamp { get; init; } = "";

    public AdapterCapabilities Capabilities { get; init; } = AdapterCapabilities.None;

    /// <summary>User-safe machine-readable reason for a non-presenting status.</summary>
    public string? Reason { get; init; }

    public static AdapterReading Waiting() => new() { Status = AdapterStatus.Waiting };

    public static AdapterReading Unavailable(string reason) =>
        new() { Status = AdapterStatus.Unavailable, Reason = reason };

    public static AdapterReading Unsupported(string reason, string? showKey = null) =>
        new() { Status = AdapterStatus.Unsupported, Reason = reason, ShowKey = showKey };
}

public sealed record PreviewImage(byte[] Content, string ContentType);

public enum AdapterFailure
{
    /// <summary>The engine rejected the call for now; nothing happened.</summary>
    Busy,

    /// <summary>The show or engine went away.</summary>
    Disconnected,

    /// <summary>No answer in time; the outcome is unknown.</summary>
    Timeout,
    SlideNotFound,
    Failed,
}

public sealed class AdapterException(AdapterFailure failure, string message, Exception? inner = null)
    : Exception(message, inner)
{
    public AdapterFailure Failure { get; } = failure;
}
