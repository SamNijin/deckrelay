using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Net.WebSockets;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.Json.Nodes;
using DeckRelay.Core.Session;
using DeckRelay.Mock;
using DeckRelay.Server.Serialization;

namespace DeckRelay.Server.Tests;

/// <summary>The real HTTPS host on loopback over synthetic content, with a client that pins its certificate.</summary>
internal sealed class HostFixture : IAsyncDisposable
{
    private readonly string _pin;

    private HostFixture(MockPresentationAdapter adapter, CompanionHost host)
    {
        Adapter = adapter;
        Host = host;
        Offer = host.CreatePairingPayload();
        _pin = Offer.CertSha256;
        Http = CreateClient(_pin);
    }

    public MockPresentationAdapter Adapter { get; }

    public CompanionHost Host { get; }

    public QrPayload Offer { get; private set; }

    public HttpClient Http { get; }

    public string? Token { get; private set; }

    public SessionSnapshot Snapshot => Host.Coordinator.Snapshot;

    public string SessionPath => $"/api/v1/sessions/{Snapshot.SessionId}";

    public static async Task<HostFixture> StartAsync(TimeProvider? time = null)
    {
        var adapter = new MockPresentationAdapter();
        var host = new CompanionHost(adapter, time);
        await host.InitializeAsync(CancellationToken.None);
        await host.StartAsync(new HostOptions { Address = IPAddress.Loopback, Port = 0, HostName = "Test host" }, CancellationToken.None);
        return new HostFixture(adapter, host);
    }

    public static async Task<HostFixture> StartPresentingAsync(int deckIndex = 1)
    {
        var fixture = await StartAsync();
        fixture.Adapter.StartShow(SyntheticDeck.Widescreen, deckIndex);
        await fixture.RefreshAsync();
        await fixture.PairAsync();
        return fixture;
    }

    public HttpClient CreateClient(string pin) => new(new SocketsHttpHandler
    {
        AllowAutoRedirect = false,
        SslOptions = { RemoteCertificateValidationCallback = (_, certificate, _, _) => Matches(certificate, pin) },
    })
    {
        BaseAddress = new Uri(Offer.BaseUrl),
    };

    public void RenewOffer() => Offer = Host.CreatePairingPayload();

    public Task<HttpResponseMessage> RequestPairingAsync(string? secret = null) => Http.PostAsJsonAsync(
        "/api/v1/pair", new { protocolVersion = 1, pairingSecret = secret ?? Offer.PairingSecret, clientName = "Test phone" });

    public async Task PairAsync()
    {
        using var response = await RequestPairingAsync();
        response.EnsureSuccessStatusCode();
        Token = (string?)(await JsonAsync(response))["accessToken"];
        Http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Token);
    }

    /// <summary>Pairs a second device with a new code and returns its token.</summary>
    public async Task<string> PairAnotherAsync()
    {
        RenewOffer();
        using var response = await RequestPairingAsync();
        response.EnsureSuccessStatusCode();
        return (string)(await JsonAsync(response))["accessToken"]!;
    }

    public async Task<HttpResponseMessage> GetAsync(string path, string token)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return await Http.SendAsync(request);
    }

    public Task RefreshAsync() => Host.Coordinator.RefreshAsync(CancellationToken.None);

    public async Task<TestSocket> ConnectAsync(string? token = null, Action<ClientWebSocketOptions>? configure = null)
    {
        var socket = new ClientWebSocket();
        socket.Options.RemoteCertificateValidationCallback = (_, certificate, _, _) => Matches(certificate, _pin);
        socket.Options.SetRequestHeader("Authorization", $"Bearer {token ?? Token}");
        socket.Options.CollectHttpResponseDetails = true;
        configure?.Invoke(socket.Options);
        var address = new UriBuilder(Offer.BaseUrl) { Scheme = "wss", Path = "/api/v1/ws" }.Uri;
        try
        {
            await socket.ConnectAsync(address, CancellationToken.None);
        }
        catch (WebSocketException exception)
        {
            var status = socket.HttpStatusCode;
            socket.Dispose();
            throw new UpgradeRefusedException(status, exception);
        }

        return new TestSocket(socket);
    }

    public static async Task<JsonNode> JsonAsync(HttpResponseMessage response) =>
        JsonNode.Parse(await response.Content.ReadAsStringAsync())!;

    public static async Task<string?> ErrorCodeAsync(HttpResponseMessage response) =>
        (string?)(await JsonAsync(response))["error"]?["code"];

    public async ValueTask DisposeAsync()
    {
        Http.Dispose();
        await Host.DisposeAsync();
    }

    private static bool Matches(X509Certificate? certificate, string pin) =>
        certificate is not null && Convert.ToHexStringLower(SHA256.HashData(certificate.GetRawCertData())) == pin;
}

internal sealed class UpgradeRefusedException(HttpStatusCode status, Exception inner) : Exception("Upgrade refused.", inner)
{
    public HttpStatusCode Status { get; } = status;
}

internal sealed class TestSocket(ClientWebSocket socket) : IDisposable
{
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(10);

    public List<string> Received { get; } = [];

    public int? CloseCode => (int?)socket.CloseStatus;

    public Task SendTextAsync(string text) =>
        socket.SendAsync(Encoding.UTF8.GetBytes(text), WebSocketMessageType.Text, true, CancellationToken.None);

    public Task SendCommandAsync(string requestId, SessionSnapshot state, string action, string? slideId = null) =>
        SendTextAsync(new JsonObject
        {
            ["type"] = "command",
            ["requestId"] = requestId,
            ["sessionId"] = state.SessionId,
            ["expectedRevision"] = state.Revision,
            ["action"] = action,
            ["slideId"] = slideId,
        }.ToJsonString());

    /// <summary>Next message, or null when the host closed the socket.</summary>
    public async Task<JsonNode?> ReceiveAsync()
    {
        using var limit = new CancellationTokenSource(Limit);
        var buffer = new byte[64 * 1024];
        var length = 0;
        while (true)
        {
            var part = await socket.ReceiveAsync(buffer.AsMemory(length), limit.Token);
            if (part.MessageType == WebSocketMessageType.Close)
            {
                await socket.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, null, limit.Token);
                return null;
            }

            length += part.Count;
            if (part.EndOfMessage)
            {
                var text = Encoding.UTF8.GetString(buffer, 0, length);
                Received.Add(text);
                return JsonNode.Parse(text);
            }
        }
    }

    public async Task<JsonNode> WaitForAsync(Func<JsonNode, bool> match)
    {
        while (await ReceiveAsync() is { } message)
        {
            if (match(message))
            {
                return message;
            }
        }

        throw new InvalidOperationException($"Closed with {CloseCode} before the expected message.");
    }

    public Task<JsonNode> WaitForAckAsync(string requestId) =>
        WaitForAsync(message => (string?)message["type"] == "command_ack" && (string?)message["requestId"] == requestId);

    public Task<JsonNode> WaitForSlideAsync(string slideId) =>
        WaitForAsync(message => (string?)message["state"]?["currentSlideId"] == slideId);

    public async Task WaitForCloseAsync()
    {
        while (await ReceiveAsync() is not null)
        {
        }
    }

    public void Dispose() => socket.Dispose();
}
