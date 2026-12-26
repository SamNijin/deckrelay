namespace DeckRelay.Core;

public enum ErrorCode
{
    InvalidPayload,

    /// <summary>The client may not do this in its current role.</summary>
    Forbidden,
    NoActiveSession,
    UnsupportedSession,
    StaleSession,
    StaleRevision,
    InvalidSlide,
    AtBoundary,

    /// <summary>The slide cannot be changed while the screen is black.</summary>
    BlackedOut,

    /// <summary>No more of this can be added until something is removed.</summary>
    LimitReached,
    Busy,
    CommandFailed,
    PreviewUnavailable,
}

/// <summary>A failure that is safe to show to a client: no content, paths or stack traces.</summary>
public sealed record DomainError(ErrorCode Code, string Message);

public sealed class DomainException(DomainError error) : Exception(error.Message)
{
    public DomainException(ErrorCode code, string message)
        : this(new DomainError(code, message))
    {
    }

    public DomainError Error { get; } = error;
}
