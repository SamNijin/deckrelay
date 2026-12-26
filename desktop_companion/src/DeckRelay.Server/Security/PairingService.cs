using System.Buffers.Text;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using DeckRelay.Core.Authorization;

namespace DeckRelay.Server.Security;

public sealed record PairingOffer(string Secret, DateTimeOffset ExpiresAt);

internal enum PairingFailure
{
    InvalidSecret,
    DeviceLimit,
    Throttled,
}

internal sealed record PairingOutcome(string? AccessToken, ClientGrant? Grant, PairingFailure? Failure);

/// <summary>Single-use pairing secrets and the client credentials they buy.</summary>
public sealed class PairingService(TimeProvider time, AccessRegister access)
{
    public static readonly TimeSpan OfferLifetime = TimeSpan.FromSeconds(120);
    public static readonly TimeSpan GrantLifetime = TimeSpan.FromHours(8);

    public const int MaxClients = 8;

    private const int MaxFailures = 5;
    private const int MaxTrackedAddresses = 256;
    private static readonly TimeSpan FailureWindow = TimeSpan.FromMinutes(1);

    private readonly Lock _lock = new();
    private readonly List<ClientGrant> _grants = [];
    private readonly Dictionary<IPAddress, Queue<DateTimeOffset>> _failures = [];
    private byte[]? _offerHash;
    private DateTimeOffset _offerExpiresAt;

    /// <summary>Replaces any earlier offer. Only the hash is retained.</summary>
    public PairingOffer CreateOffer()
    {
        var secret = RandomToken();
        lock (_lock)
        {
            _offerHash = Hash(secret);
            _offerExpiresAt = time.GetUtcNow() + OfferLifetime;
            return new PairingOffer(secret, _offerExpiresAt);
        }
    }

    /// <summary>Ends one client's access at once. Does nothing when it has already ended.</summary>
    public void Revoke(string clientId)
    {
        ClientGrant? grant;
        lock (_lock)
        {
            grant = _grants.Find(candidate => candidate.ClientId == clientId);
        }

        if (grant is not null)
        {
            End(grant);
        }
    }

    /// <summary>Ends all access and withdraws the current offer.</summary>
    public void RevokeAll()
    {
        ClientGrant[] grants;
        lock (_lock)
        {
            _offerHash = null;
            grants = [.. _grants];
        }

        foreach (var grant in grants)
        {
            End(grant);
        }
    }

    internal PairingOutcome Redeem(string secret, string clientName, IPAddress remote)
    {
        EndExpired();
        string token;
        ClientGrant grant;
        lock (_lock)
        {
            var now = time.GetUtcNow();
            if (IsThrottled(remote, now))
            {
                return new PairingOutcome(null, null, PairingFailure.Throttled);
            }

            if (_offerHash is null || now >= _offerExpiresAt || !Matches(_offerHash, secret))
            {
                RecordFailure(remote, now);
                return new PairingOutcome(null, null, PairingFailure.InvalidSecret);
            }

            if (_grants.Count >= MaxClients)
            {
                return new PairingOutcome(null, null, PairingFailure.DeviceLimit);
            }

            _offerHash = null;
            _failures.Remove(remote);
            token = RandomToken();
            grant = new ClientGrant(Hash(token), now + GrantLifetime, GrantLifetime, time);
            _grants.Add(grant);
        }

        access.Add(grant.ClientId, clientName);

        // Also covers a revocation that ran before the client was added: it then ends right here.
        grant.Ended.Register(() => End(grant));
        return new PairingOutcome(token, grant, null);
    }

    internal ClientGrant? Authenticate(string? authorization)
    {
        const string Scheme = "Bearer ";
        if (authorization is null || !authorization.StartsWith(Scheme, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var candidate = Hash(authorization[Scheme.Length..]);
        lock (_lock)
        {
            return _grants.Find(grant => IsLive(grant) && CryptographicOperations.FixedTimeEquals(grant.TokenHash, candidate));
        }
    }

    private bool IsLive(ClientGrant grant) => !grant.Ended.IsCancellationRequested && time.GetUtcNow() < grant.ExpiresAt;

    private void EndExpired()
    {
        ClientGrant[] expired;
        lock (_lock)
        {
            expired = [.. _grants.Where(grant => !IsLive(grant))];
        }

        foreach (var grant in expired)
        {
            End(grant);
        }
    }

    /// <summary>Safe to repeat, and to run again from the grant's own cancellation.</summary>
    private void End(ClientGrant grant)
    {
        lock (_lock)
        {
            _grants.Remove(grant);
        }

        grant.End();
        access.Remove(grant.ClientId);
    }

    private bool IsThrottled(IPAddress remote, DateTimeOffset now)
    {
        if (!_failures.TryGetValue(remote, out var recent))
        {
            return false;
        }

        while (recent.TryPeek(out var oldest) && now - oldest >= FailureWindow)
        {
            recent.Dequeue();
        }

        return recent.Count >= MaxFailures;
    }

    private void RecordFailure(IPAddress remote, DateTimeOffset now)
    {
        if (!_failures.TryGetValue(remote, out var recent))
        {
            if (_failures.Count >= MaxTrackedAddresses)
            {
                _failures.Clear();
            }

            _failures[remote] = recent = new Queue<DateTimeOffset>();
        }

        recent.Enqueue(now);
    }

    private static string RandomToken() => Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(32));

    private static byte[] Hash(string value) => SHA256.HashData(Encoding.UTF8.GetBytes(value));

    private static bool Matches(byte[] hash, string candidate) =>
        CryptographicOperations.FixedTimeEquals(hash, Hash(candidate));
}
