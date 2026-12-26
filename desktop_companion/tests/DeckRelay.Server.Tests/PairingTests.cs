using System.Net;
using System.Text;
using DeckRelay.Core.Authorization;
using DeckRelay.Server.Security;

namespace DeckRelay.Server.Tests;

public class PairingTests
{
    [Fact]
    public async Task TC_F_003_02_Every_endpoint_requires_a_token()
    {
        await using var fixture = await HostFixture.StartPresentingAsync();
        using var stranger = fixture.CreateClient(fixture.Offer.CertSha256);
        string[] paths =
        [
            "/api/v1/session",
            $"{fixture.SessionPath}/slides",
            $"{fixture.SessionPath}/slides/slide-1/image?rev=1",
            $"{fixture.SessionPath}/slides/slide-1/notes?rev=1",
            "/api/v1/ws",
        ];
        foreach (var path in paths)
        {
            using var missing = await stranger.GetAsync(path);
            Assert.Equal((path, HttpStatusCode.Unauthorized), (path, missing.StatusCode));
            using var request = new HttpRequestMessage(HttpMethod.Get, path);
            request.Headers.Add("Authorization", "Bearer wrong");
            using var wrong = await stranger.SendAsync(request);
            Assert.Equal((path, HttpStatusCode.Unauthorized), (path, wrong.StatusCode));
        }

        var refused = await Assert.ThrowsAsync<UpgradeRefusedException>(() => fixture.ConnectAsync("wrong"));
        Assert.Equal(HttpStatusCode.Unauthorized, refused.Status);
    }

    [Fact]
    public async Task TC_F_003_02_A_wrong_pin_fails_before_any_request_is_sent()
    {
        await using var fixture = await HostFixture.StartAsync();
        using var client = fixture.CreateClient(new string('0', 64));
        await Assert.ThrowsAsync<HttpRequestException>(() => client.GetAsync("/api/v1/session"));
    }

    [Fact]
    public async Task TC_F_003_02_Secret_is_single_use_and_the_device_count_is_limited()
    {
        await using var fixture = await HostFixture.StartAsync();
        await fixture.PairAsync();
        using var reused = await fixture.RequestPairingAsync();
        Assert.Equal(HttpStatusCode.Unauthorized, reused.StatusCode);

        for (var paired = 1; paired < PairingService.MaxClients; paired++)
        {
            fixture.RenewOffer();
            using var another = await fixture.RequestPairingAsync();
            Assert.Equal(HttpStatusCode.OK, another.StatusCode);
        }

        fixture.RenewOffer();
        using var excess = await fixture.RequestPairingAsync();
        Assert.Equal((HttpStatusCode.Conflict, "device_limit"), (excess.StatusCode, await HostFixture.ErrorCodeAsync(excess)));

        fixture.Host.Pairing.RevokeAll();
        fixture.RenewOffer();
        await fixture.PairAsync();
    }

    [Theory]
    [InlineData("")]
    [InlineData("{")]
    [InlineData("null")]
    [InlineData("{\"protocolVersion\":2,\"pairingSecret\":\"x\",\"clientName\":\"y\"}")]
    [InlineData("{\"protocolVersion\":1,\"pairingSecret\":\"x\"}")]
    public async Task Malformed_pairing_requests_are_rejected(string body)
    {
        await using var fixture = await HostFixture.StartAsync();
        using var content = new StringContent(body, Encoding.UTF8, "application/json");
        using var response = await fixture.Http.PostAsync("/api/v1/pair", content);
        Assert.Equal((HttpStatusCode.BadRequest, "invalid_payload"), (response.StatusCode, await HostFixture.ErrorCodeAsync(response)));
    }

    [Fact]
    public async Task Repeated_guesses_are_throttled_even_with_the_right_secret()
    {
        await using var fixture = await HostFixture.StartAsync();
        for (var attempt = 0; attempt < 5; attempt++)
        {
            using var guess = await fixture.RequestPairingAsync("guess");
            Assert.Equal(HttpStatusCode.Unauthorized, guess.StatusCode);
        }

        using var response = await fixture.RequestPairingAsync();
        Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
    }

    [Fact]
    public async Task TC_F_003_02_Revoking_closes_the_socket_and_rejects_the_token()
    {
        await using var fixture = await HostFixture.StartPresentingAsync();
        using var socket = await fixture.ConnectAsync();
        await socket.ReceiveAsync();

        fixture.Host.Pairing.RevokeAll();
        await socket.WaitForCloseAsync();
        Assert.Equal(4401, socket.CloseCode);
        using var response = await fixture.Http.GetAsync("/api/v1/session");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public void TC_F_003_02_Secret_and_token_expire()
    {
        var time = new ManualTime();
        var access = new AccessRegister();
        var pairing = new PairingService(time, access);
        var secret = pairing.CreateOffer().Secret;
        time.Advance(PairingService.OfferLifetime);
        Assert.Equal(PairingFailure.InvalidSecret, pairing.Redeem(secret, "phone", IPAddress.Loopback).Failure);

        var outcome = pairing.Redeem(pairing.CreateOffer().Secret, "phone", IPAddress.Loopback);
        Assert.NotNull(pairing.Authenticate($"Bearer {outcome.AccessToken}"));
        time.Advance(PairingService.GrantLifetime);
        Assert.Null(pairing.Authenticate($"Bearer {outcome.AccessToken}"));

        // The expired presenter does not keep control from the next device.
        pairing.Redeem(pairing.CreateOffer().Secret, "new phone", IPAddress.Loopback);
        var only = Assert.Single(access.Clients);
        Assert.Equal(("new phone", ClientRole.Presenter), (only.Name, only.Role));
    }

    /// <summary>Moves the clock without firing timers, so expiry is checked by time alone.</summary>
    private sealed class ManualTime : TimeProvider
    {
        private DateTimeOffset _now = new(2026, 1, 1, 9, 0, 0, TimeSpan.Zero);

        public override DateTimeOffset GetUtcNow() => _now;

        public void Advance(TimeSpan amount) => _now += amount;
    }
}
