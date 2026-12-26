using System.Buffers.Text;
using System.Net;
using System.Security.Cryptography;
using System.Text;

namespace DeckRelay.Server.Security;

public sealed record PairingOffer(string Secret, DateTimeOffset ExpiresAt);

internal enum PairingFailure
{
    InvalidSecret,
    AlreadyPaired,
    Throttled,
}

internal sealed record PairingOutcome(string? AccessToken, ControllerGrant? Grant, PairingFailure? Failure);

/// <summary>Single-use pairing secrets and the one controller credential they buy.</summary>
public sealed class PairingService(TimeProvider time)
{
    public static readonly TimeSpan OfferLifetime = TimeSpan.FromSeconds(120);
    public static readonly TimeSpan GrantLifetime = TimeSpan.FromHours(8);

    private const int MaxFailures = 5;
    private const int MaxTrackedAddresses = 256;
    private static readonly TimeSpan FailureWindow = TimeSpan.FromMinutes(1);

    private readonly Lock _lock = new();
    private readonly Dictionary<IPAddress, Queue<DateTimeOffset>> _failures = [];
    private byte[]? _offerHash;
    private DateTimeOffset _offerExpiresAt;
    private ControllerGrant? _grant;

    /// <summary>Raised after a controller pairs or is revoked.</summary>
    public event Action? ControllerChanged;

    public ControllerGrant? Controller
    {
        get
        {
            lock (_lock)
            {
                return Live(_grant);
            }
        }
    }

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

    public void Revoke()
    {
        ControllerGrant? ended;
        lock (_lock)
        {
            _offerHash = null;
            ended = _grant;
            _grant = null;
        }

        if (ended is not null)
        {
            ended.End();
            ControllerChanged?.Invoke();
        }
    }

    internal PairingOutcome Redeem(string secret, string clientName, IPAddress remote)
    {
        string token;
        ControllerGrant grant;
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

            if (Live(_grant) is not null)
            {
                return new PairingOutcome(null, null, PairingFailure.AlreadyPaired);
            }

            _offerHash = null;
            _failures.Remove(remote);
            token = RandomToken();
            grant = new ControllerGrant(Hash(token), clientName, now + GrantLifetime, GrantLifetime, time);
            _grant = grant;
        }

        ControllerChanged?.Invoke();
        return new PairingOutcome(token, grant, null);
    }

    internal ControllerGrant? Authenticate(string? authorization)
    {
        const string Scheme = "Bearer ";
        if (authorization is null || !authorization.StartsWith(Scheme, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        lock (_lock)
        {
            var grant = Live(_grant);
            return grant is not null && Matches(grant.TokenHash, authorization[Scheme.Length..]) ? grant : null;
        }
    }

    private ControllerGrant? Live(ControllerGrant? grant) =>
        grant is not null && !grant.Ended.IsCancellationRequested && time.GetUtcNow() < grant.ExpiresAt ? grant : null;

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
