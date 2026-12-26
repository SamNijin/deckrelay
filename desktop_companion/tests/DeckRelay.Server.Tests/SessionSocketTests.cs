using System.Net;
using DeckRelay.Mock;

namespace DeckRelay.Server.Tests;

public class SessionSocketTests
{
    [Fact]
    public async Task TC_F_004_02_Socket_starts_with_full_state_and_follows_the_computer()
    {
        await using var fixture = await HostFixture.StartPresentingAsync(5);
        using var socket = await fixture.ConnectAsync();
        var first = await socket.ReceiveAsync();
        Assert.Equal(("session_state", "slide-5"), ((string?)first!["type"], (string?)first["state"]!["currentSlideId"]));

        fixture.Adapter.NavigateExternally(6);
        var moved = await socket.WaitForSlideAsync("slide-6");
        Assert.Equal("slide-5", (string?)moved["state"]!["previousSlideId"]);
    }

    [Fact]
    public async Task TC_F_004_02_Commands_are_acknowledged_and_duplicates_do_not_move_again()
    {
        await using var fixture = await HostFixture.StartPresentingAsync();
        using var socket = await fixture.ConnectAsync();
        var state = fixture.Snapshot;
        await socket.SendCommandAsync("one", state, "next");
        var ack = await socket.WaitForAckAsync("one");
        await socket.SendCommandAsync("one", state, "next");
        var repeated = await socket.WaitForAckAsync("one");

        Assert.True((bool)ack["ok"]!);
        Assert.Equal(ack.ToJsonString(), repeated.ToJsonString());
        Assert.Equal(1, fixture.Adapter.NavigationCount);
    }

    [Fact]
    public async Task TC_F_004_02_Stale_commands_are_refused()
    {
        await using var fixture = await HostFixture.StartPresentingAsync();
        using var socket = await fixture.ConnectAsync();
        var old = fixture.Snapshot;
        fixture.Adapter.NavigateExternally(3);
        await fixture.RefreshAsync();
        await socket.SendCommandAsync("late", old, "next");
        var ack = await socket.WaitForAckAsync("late");
        Assert.Equal((false, "stale_revision"), ((bool)ack["ok"]!, (string?)ack["error"]!["code"]));
        Assert.Equal(fixture.Snapshot.Revision, (long)ack["stateRevision"]!);
    }

    [Fact]
    public async Task TC_F_016_02_Blackout_blocks_navigation_and_refuses_stale_commands()
    {
        await using var fixture = await HostFixture.StartPresentingAsync(3);
        using var socket = await fixture.ConnectAsync();
        var old = fixture.Snapshot;
        await socket.SendCommandAsync("black", old, "blackout");
        Assert.True((bool)(await socket.WaitForAckAsync("black"))["ok"]!);

        await socket.SendCommandAsync("next", fixture.Snapshot, "next");
        Assert.Equal("blacked_out", (string?)(await socket.WaitForAckAsync("next"))["error"]!["code"]);
        await socket.SendCommandAsync("late", old, "resume");
        Assert.Equal("stale_revision", (string?)(await socket.WaitForAckAsync("late"))["error"]!["code"]);
        Assert.True(fixture.Snapshot.IsBlackedOut);
        Assert.Equal("slide-3", fixture.Snapshot.Current!.SlideId);
    }

    [Fact]
    public async Task TC_F_006_02_A_burst_of_taps_moves_once()
    {
        await using var fixture = await HostFixture.StartPresentingAsync();
        using var socket = await fixture.ConnectAsync();
        var state = fixture.Snapshot;
        for (var tap = 0; tap < 6; tap++)
        {
            await socket.SendCommandAsync($"tap-{tap}", state, "next");
        }

        await socket.WaitForAckAsync("tap-5");
        Assert.Equal(1, fixture.Adapter.NavigationCount);
        Assert.Equal("slide-2", fixture.Snapshot.Current!.SlideId);
    }

    [Fact]
    public async Task TC_F_007_02_Goto_checks_the_slide()
    {
        await using var fixture = await HostFixture.StartPresentingAsync();
        using var socket = await fixture.ConnectAsync();
        await socket.SendCommandAsync("hidden", fixture.Snapshot, "goto_slide", "slide-4");
        Assert.Equal("invalid_slide", (string?)(await socket.WaitForAckAsync("hidden"))["error"]!["code"]);
        await socket.SendCommandAsync("jump", fixture.Snapshot, "goto_slide", "slide-12");
        Assert.True((bool)(await socket.WaitForAckAsync("jump"))["ok"]!);
        Assert.Equal(12, fixture.Snapshot.Current!.DeckIndex);
    }

    [Fact]
    public async Task TC_F_011_02_Dropping_the_socket_mid_command_never_repeats_it()
    {
        await using var fixture = await HostFixture.StartPresentingAsync();
        fixture.Adapter.NavigationDelay = TimeSpan.FromMilliseconds(200);
        using (var socket = await fixture.ConnectAsync())
        {
            await socket.SendCommandAsync("lost", fixture.Snapshot, "next");
            await Task.Delay(50);
        }

        using var again = await fixture.ConnectAsync();
        await again.WaitForSlideAsync("slide-2");
        Assert.Equal(1, fixture.Adapter.NavigationCount);
    }

    [Fact]
    public async Task Invalid_messages_are_refused_or_close_the_socket()
    {
        await using var fixture = await HostFixture.StartPresentingAsync();
        using (var socket = await fixture.ConnectAsync())
        {
            await socket.SendTextAsync("{\"type\":\"command\",\"requestId\":\"r\",\"action\":\"quit\"}");
            Assert.Equal("invalid_payload", (string?)(await socket.WaitForAckAsync("r"))["error"]!["code"]);
            await socket.SendTextAsync("garbage");
            await socket.WaitForCloseAsync();
            Assert.Equal(1008, socket.CloseCode);
        }

        using var large = await fixture.ConnectAsync();
        await large.SendTextAsync(new string('x', 5000));
        await large.WaitForCloseAsync();
        Assert.Equal(1009, large.CloseCode);
    }

    [Fact]
    public async Task A_newer_connection_replaces_the_older_one()
    {
        await using var fixture = await HostFixture.StartPresentingAsync();
        using var older = await fixture.ConnectAsync();
        await older.ReceiveAsync();
        using var newer = await fixture.ConnectAsync();
        await older.WaitForCloseAsync();
        Assert.Equal(4409, older.CloseCode);
        await newer.SendCommandAsync("new", fixture.Snapshot, "next");
        Assert.True((bool)(await newer.WaitForAckAsync("new"))["ok"]!);
    }

    [Fact]
    public async Task Browser_origins_are_refused()
    {
        await using var fixture = await HostFixture.StartPresentingAsync();
        var refused = await Assert.ThrowsAsync<UpgradeRefusedException>(() =>
            fixture.ConnectAsync(configure: options => options.SetRequestHeader("Origin", "https://example.com")));
        Assert.Equal(HttpStatusCode.Forbidden, refused.Status);
    }

    [Fact]
    public async Task TC_F_012_02_Show_end_and_replacement_reach_the_client()
    {
        await using var fixture = await HostFixture.StartPresentingAsync();
        using var socket = await fixture.ConnectAsync();
        fixture.Adapter.EndShow();
        var waiting = await socket.WaitForAsync(message => (string?)message["state"]?["status"] == "waiting");
        Assert.Null(waiting["state"]!["sessionId"]);
        fixture.Adapter.StartShow(SyntheticDeck.Standard, 2);
        Assert.Equal(6, (int)(await socket.WaitForSlideAsync("slide-2"))["state"]!["totalVisibleSlides"]!);
    }
}
