using System.Net;
using System.Net.Sockets;
using DeckRelay.Core.Adapters;
using DeckRelay.Mock;

namespace DeckRelay.Server.Tests;

public class HostLifecycleTests
{
    private static readonly HostOptions Loopback = new() { Address = IPAddress.Loopback, Port = 0 };

    [Fact]
    public async Task TC_F_001_01_Start_and_stop_are_idempotent_and_restartable()
    {
        var events = new List<string>();
        var host = new CompanionHost(new MockPresentationAdapter());
        host.Diagnostic += events.Add;
        await host.StopAsync();
        Assert.False(host.IsRunning);

        await Task.WhenAll(host.StartAsync(Loopback, default), host.StartAsync(Loopback, default));
        var first = host.CreatePairingPayload();
        await Task.WhenAll(host.StopAsync(), host.StopAsync());
        Assert.False(host.IsRunning);
        Assert.Throws<InvalidOperationException>(host.CreatePairingPayload);

        await host.StartAsync(Loopback, default);
        Assert.NotEqual(first.CertSha256, host.CreatePairingPayload().CertSha256);
        await host.DisposeAsync();
        await host.DisposeAsync();
        Assert.Equal(2, events.Count(text => text == "Connection started."));
        Assert.Equal(2, events.Count(text => text == "Connection stopped."));
    }

    [Fact]
    public async Task TC_F_001_01_Stopping_closes_sockets_and_revokes_the_controller()
    {
        await using var fixture = await HostFixture.StartPresentingAsync();
        using var socket = await fixture.ConnectAsync();
        await socket.ReceiveAsync();
        var stop = fixture.Host.StopAsync();
        await socket.WaitForCloseAsync();
        await stop.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Empty(fixture.Host.Coordinator.Access.Clients);
        await Assert.ThrowsAsync<HttpRequestException>(() => fixture.Http.GetAsync("/api/v1/session"));
    }

    [Fact]
    public async Task TC_F_001_02_Port_conflict_is_reported()
    {
        using var occupied = new TcpListener(IPAddress.Loopback, 0);
        occupied.Start();
        await using var host = new CompanionHost(new MockPresentationAdapter());
        var options = Loopback with { Port = ((IPEndPoint)occupied.LocalEndpoint).Port };
        var failure = await Assert.ThrowsAsync<HostStartException>(() => host.StartAsync(options, default));
        Assert.Equal(HostStartFailure.PortInUse, failure.Failure);
        Assert.False(host.IsRunning);
    }

    [Theory]
    [InlineData("0.0.0.0", true, false)]
    [InlineData("8.8.8.8", true, false)]
    [InlineData("127.0.0.1", false, false)]
    [InlineData("192.168.1.10", true, true)]
    [InlineData("192.168.1.10", false, true)]
    public async Task TC_F_001_02_Public_wildcard_and_plaintext_binds_are_refused(string address, bool synthetic, bool plaintext)
    {
        await using var host = new CompanionHost(synthetic ? new MockPresentationAdapter() : new RealAdapterStub());
        var options = new HostOptions { Address = IPAddress.Parse(address), AllowPlaintext = plaintext };
        var failure = await Assert.ThrowsAsync<HostStartException>(() => host.StartAsync(options, default));
        Assert.Equal(HostStartFailure.AddressNotAllowed, failure.Failure);
    }

    [Theory]
    [InlineData("10.0.0.4", true)]
    [InlineData("172.16.0.1", true)]
    [InlineData("172.32.0.1", false)]
    [InlineData("192.168.0.1", true)]
    [InlineData("169.254.1.1", true)]
    [InlineData("100.64.0.1", false)]
    public void Private_ranges_are_recognized(string address, bool expected) =>
        Assert.Equal(expected, LanAddresses.IsPrivate(IPAddress.Parse(address)));

    /// <summary>Stands in for an adapter with real content.</summary>
    private sealed class RealAdapterStub : IPresentationAdapter
    {
        public event Action? Changed
        {
            add { }
            remove { }
        }

        public bool IsSynthetic => false;

        public Task<AdapterReading> ReadAsync(CancellationToken cancellationToken) => Task.FromResult(AdapterReading.Waiting());

        public Task NavigateAsync(string showKey, int deckIndex, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task SetBlackoutAsync(string showKey, bool blackout, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<PreviewImage> ExportPreviewAsync(string showKey, string slideId, int maxLongEdge, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<string> GetNotesAsync(string showKey, string slideId, CancellationToken cancellationToken) => throw new NotSupportedException();

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}
