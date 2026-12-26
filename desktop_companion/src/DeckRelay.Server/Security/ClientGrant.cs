using System.Diagnostics.CodeAnalysis;

namespace DeckRelay.Server.Security;

/// <summary>Credential of one paired client. The token itself is never kept, only its hash.</summary>
[SuppressMessage(
    "Design", "CA1001", Justification = "Requests may still read Ended after revocation; cancelling already frees its timer.")]
public sealed class ClientGrant
{
    private readonly CancellationTokenSource _ended;

    internal ClientGrant(byte[] tokenHash, DateTimeOffset expiresAt, TimeSpan lifetime, TimeProvider time)
    {
        TokenHash = tokenHash;
        ExpiresAt = expiresAt;
        _ended = new CancellationTokenSource(lifetime, time);
    }

    /// <summary>Identifies this pairing for roles and command deduplication.</summary>
    public string ClientId { get; } = Guid.NewGuid().ToString("N");

    public DateTimeOffset ExpiresAt { get; }

    /// <summary>Cancelled on revocation or expiry; ends sockets and requests in progress.</summary>
    public CancellationToken Ended => _ended.Token;

    internal byte[] TokenHash { get; }

    internal void End() => _ended.Cancel();
}
