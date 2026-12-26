using System.Diagnostics.CodeAnalysis;

namespace DeckRelay.Server.Security;

/// <summary>Access held by the paired controller. The token itself is never kept, only its hash.</summary>
[SuppressMessage(
    "Design", "CA1001", Justification = "Requests may still read Ended after revocation; cancelling already frees its timer.")]
public sealed class ControllerGrant
{
    private readonly CancellationTokenSource _ended;

    internal ControllerGrant(byte[] tokenHash, string clientName, DateTimeOffset expiresAt, TimeSpan lifetime, TimeProvider time)
    {
        TokenHash = tokenHash;
        ClientName = clientName;
        ExpiresAt = expiresAt;
        _ended = new CancellationTokenSource(lifetime, time);
    }

    /// <summary>Scopes command deduplication to this pairing.</summary>
    public string ClientId { get; } = Guid.NewGuid().ToString("N");

    public string ClientName { get; }

    public DateTimeOffset ExpiresAt { get; }

    /// <summary>Cancelled on revocation or expiry; ends sockets and requests in progress.</summary>
    public CancellationToken Ended => _ended.Token;

    internal byte[] TokenHash { get; }

    internal void End() => _ended.Cancel();
}
