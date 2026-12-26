using System.Net;
using System.Text.Json.Nodes;

namespace DeckRelay.Server.Tests;

/// <summary>Two devices on the real HTTPS host. The first is the presenter, the second a viewer.</summary>
public class RoleTests
{
    [Fact]
    public async Task TC_F_017_01_Viewer_follows_but_cannot_command_or_read_notes()
    {
        await using var fixture = await HostFixture.StartPresentingAsync(5);
        await fixture.Host.Coordinator.SetNotesSharingAsync(true, default);
        var token = await fixture.PairAnotherAsync();
        using var viewer = await fixture.ConnectAsync(token);
        var state = (await viewer.WaitForSlideAsync("slide-5"))["state"]!;
        Assert.Equal(
            ("viewer", false, false, false, true),
            (Role(state), Can(state, "navigate"), Can(state, "blackout"), (bool)state["speakerNotesEnabled"]!, Can(state, "preview")));

        foreach (var (action, slideId) in new[] { ("next", null), ("previous", null), ("goto_slide", "slide-6"), ("blackout", null), ("resume", null), ("timer_set", null), ("timer_pause", null), ("timer_resume", null), ("timer_reset", null) })
        {
            await viewer.SendCommandAsync(action, fixture.Snapshot, action, slideId);
            Assert.Equal("forbidden", (string?)(await viewer.WaitForAckAsync(action))["error"]!["code"]);
        }

        Assert.Equal((0, 0), (fixture.Adapter.NavigationCount, fixture.Adapter.BlackoutCount));
        var path = $"{fixture.SessionPath}/slides/slide-5/notes?rev=1";
        Assert.Equal("disabled", await NotesStatusAsync(fixture, path, token));
        Assert.Equal("available", await NotesStatusAsync(fixture, path, fixture.Token!));

        var viewerId = fixture.Host.Coordinator.Access.Clients[1].ClientId;
        fixture.Host.Coordinator.Access.SetNotesGranted(viewerId, true);
        await viewer.WaitForAsync(message => (bool?)message["state"]?["speakerNotesEnabled"] == true);
        Assert.Equal("available", await NotesStatusAsync(fixture, path, token));

        fixture.Adapter.NavigateExternally(6);
        await viewer.WaitForSlideAsync("slide-6");
    }

    [Fact]
    public async Task TC_F_017_02_Transfer_tells_both_devices_and_moves_control_and_notes()
    {
        await using var fixture = await HostFixture.StartPresentingAsync();
        await fixture.Host.Coordinator.SetNotesSharingAsync(true, default);
        var token = await fixture.PairAnotherAsync();
        using var first = await fixture.ConnectAsync();
        using var second = await fixture.ConnectAsync(token);
        await first.WaitForSlideAsync("slide-1");
        await second.WaitForSlideAsync("slide-1");

        await fixture.Host.Coordinator.TransferControlAsync(fixture.Host.Coordinator.Access.Clients[1].ClientId, default);
        var demoted = await first.WaitForAsync(message => Role(message["state"]) == "viewer");
        var promoted = await second.WaitForAsync(message => Role(message["state"]) == "presenter");
        Assert.False((bool)demoted["state"]!["speakerNotesEnabled"]!);
        Assert.True((bool)promoted["state"]!["speakerNotesEnabled"]!);

        // The former presenter still holds a valid token and the current revision.
        await first.SendCommandAsync("old", fixture.Snapshot, "next");
        Assert.Equal("forbidden", (string?)(await first.WaitForAckAsync("old"))["error"]!["code"]);
        await second.SendCommandAsync("new", fixture.Snapshot, "next");
        Assert.True((bool)(await second.WaitForAckAsync("new"))["ok"]!);
        Assert.Equal(1, fixture.Adapter.NavigationCount);
    }

    [Fact]
    public async Task TC_F_018_02_Operator_revokes_one_device_and_every_request_of_it_fails()
    {
        await using var fixture = await HostFixture.StartPresentingAsync();
        var token = await fixture.PairAnotherAsync();
        using var first = await fixture.ConnectAsync();
        using var second = await fixture.ConnectAsync(token);
        await second.WaitForSlideAsync("slide-1");
        await first.WaitForSlideAsync("slide-1");
        var access = fixture.Host.Coordinator.Access;
        Assert.All(access.Clients, client => Assert.True(client.IsConnected));

        fixture.Host.Pairing.Revoke(access.Clients[1].ClientId);
        await second.WaitForCloseAsync();
        Assert.Equal(4401, second.CloseCode);
        foreach (var path in new[]
        {
            "/api/v1/session",
            $"{fixture.SessionPath}/slides",
            $"{fixture.SessionPath}/slides/slide-1/image?rev=1",
            $"{fixture.SessionPath}/slides/slide-1/notes?rev=1",
        })
        {
            using var refused = await fixture.GetAsync(path, token);
            Assert.Equal((path, HttpStatusCode.Unauthorized), (path, refused.StatusCode));
        }

        await Assert.ThrowsAsync<UpgradeRefusedException>(() => fixture.ConnectAsync(token));
        await first.SendCommandAsync("go", fixture.Snapshot, "next");
        Assert.True((bool)(await first.WaitForAckAsync("go"))["ok"]!);
    }

    [Fact]
    public async Task A_request_for_control_reaches_the_operator_and_grants_nothing()
    {
        await using var fixture = await HostFixture.StartPresentingAsync();
        var token = await fixture.PairAnotherAsync();
        using var viewer = await fixture.ConnectAsync(token);
        await viewer.WaitForSlideAsync("slide-1");
        await viewer.SendTextAsync("{\"type\":\"control_request\",\"requestId\":\"ask\"}");
        var asked = await viewer.WaitForAsync(message => (bool?)message["state"]?["controlRequested"] == true);
        Assert.Equal(("viewer", 2), (Role(asked["state"]), (int)asked["state"]!["deviceNumber"]!));
        Assert.True((bool)(await viewer.WaitForAckAsync("ask"))["ok"]!);
        Assert.True(fixture.Host.Coordinator.Access.Clients[1].ControlRequested);

        await viewer.SendCommandAsync("try", fixture.Snapshot, "next");
        Assert.Equal("forbidden", (string?)(await viewer.WaitForAckAsync("try"))["error"]!["code"]);
    }

    [Fact]
    public async Task TC_F_019_02_All_devices_show_the_same_timer_and_only_the_presenter_changes_it()
    {
        await using var fixture = await HostFixture.StartPresentingAsync(3);
        var token = await fixture.PairAnotherAsync();
        using var presenter = await fixture.ConnectAsync();
        using var viewer = await fixture.ConnectAsync(token);
        await presenter.WaitForSlideAsync("slide-3");
        var before = (await viewer.WaitForSlideAsync("slide-3"))["state"]!;
        Assert.False(Can(before, "sharedTimer"));
        Assert.True((bool)before["sharedTimer"]!["running"]!);

        await viewer.SendCommandAsync("no", fixture.Snapshot, "timer_pause");
        Assert.Equal("forbidden", (string?)(await viewer.WaitForAckAsync("no"))["error"]!["code"]);
        await presenter.SendCommandAsync("yes", fixture.Snapshot, "timer_pause");
        static bool Paused(JsonNode message) => (bool?)message["state"]?["sharedTimer"]?["running"] == false;
        var first = (await presenter.WaitForAsync(Paused))["state"]!;
        var second = (await viewer.WaitForAsync(Paused))["state"]!;
        Assert.Equal(first["sharedTimer"]!.ToJsonString(), second["sharedTimer"]!.ToJsonString());
        Assert.Equal("slide-3", (string?)second["currentSlideId"]);
        Assert.Equal(0, fixture.Adapter.NavigationCount);
    }

    [Fact]
    public async Task TC_F_014_02_Pointer_belongs_to_the_presenter_and_ends_with_control_or_connection()
    {
        await using var fixture = await HostFixture.StartPresentingAsync(3);
        var pointer = fixture.Host.LaserPointer;
        var token = await fixture.PairAnotherAsync();
        using var presenter = await fixture.ConnectAsync();
        using var viewer = await fixture.ConnectAsync(token);
        await presenter.WaitForSlideAsync("slide-3");
        await viewer.WaitForSlideAsync("slide-3");
        string Move(double x) => new JsonObject
        {
            ["type"] = "pointer",
            ["sessionId"] = fixture.Snapshot.SessionId,
            ["slideId"] = "slide-3",
            ["x"] = x,
            ["y"] = 0.5,
        }.ToJsonString();

        // The acknowledged request after it proves that the viewer's move was handled.
        await viewer.SendTextAsync(Move(0.1));
        await viewer.SendTextAsync("{\"type\":\"control_request\",\"requestId\":\"after\"}");
        await viewer.WaitForAckAsync("after");
        Assert.Null(pointer.Current);

        await presenter.SendTextAsync("{\"type\":\"pointer\",\"x\":9}");
        await presenter.SendTextAsync(Move(0.2));
        await UntilAsync(() => pointer.Current?.X == 0.2);
        var access = fixture.Host.Coordinator.Access;
        await fixture.Host.Coordinator.TransferControlAsync(access.Clients[1].ClientId, default);
        Assert.Null(pointer.Current);

        await viewer.SendTextAsync(Move(0.3));
        await UntilAsync(() => pointer.Current?.X == 0.3);
        viewer.Dispose();
        await UntilAsync(() => pointer.Current is null);
        Assert.False(access.Clients[1].IsConnected);
    }

    [Fact]
    public async Task TC_F_015_02_Drawings_need_the_presenter_and_end_with_control_or_connection()
    {
        await using var fixture = await HostFixture.StartPresentingAsync(3);
        var token = await fixture.PairAnotherAsync();
        using var first = await fixture.ConnectAsync();
        using var second = await fixture.ConnectAsync(token);
        await first.WaitForSlideAsync("slide-3");
        await second.WaitForSlideAsync("slide-3");
        string Draw(string requestId, int points = 2) => new JsonObject
        {
            ["type"] = "command",
            ["requestId"] = requestId,
            ["sessionId"] = fixture.Snapshot.SessionId,
            ["expectedRevision"] = fixture.Snapshot.Revision,
            ["action"] = "draw",
            ["color"] = "blue",
            ["width"] = "thick",
            ["points"] = new JsonArray([.. Enumerable.Repeat(0, 2 * points).Select(_ => (JsonNode)0.1234)]),
        }.ToJsonString();

        await second.SendTextAsync(Draw("viewer"));
        Assert.Equal("forbidden", (string?)(await second.WaitForAckAsync("viewer"))["error"]!["code"]);

        // The longest stroke fits into one message.
        await first.SendTextAsync(Draw("long", 200));
        Assert.True((bool)(await first.WaitForAckAsync("long"))["ok"]!);
        await second.WaitForAsync(message => (int?)message["state"]?["drawingCount"] == 1);
        var access = fixture.Host.Coordinator.Access;
        await fixture.Host.Coordinator.TransferControlAsync(access.Clients[1].ClientId, default);
        await second.WaitForAsync(message => (int?)message["state"]?["drawingCount"] == 0);

        await second.SendTextAsync(Draw("again"));
        Assert.True((bool)(await second.WaitForAckAsync("again"))["ok"]!);
        second.Dispose();
        await UntilAsync(() => fixture.Snapshot.Drawings is null);
        Assert.Equal((0, 0), (fixture.Adapter.NavigationCount, fixture.Adapter.BlackoutCount));
    }

    private static async Task UntilAsync(Func<bool> condition)
    {
        // Far below the two seconds after which a silent pointer disappears anyway.
        using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(1.5));
        while (!condition())
        {
            await Task.Delay(5, limit.Token);
        }
    }

    private static string? Role(JsonNode? state) => (string?)state?["role"];

    private static bool Can(JsonNode state, string capability) => (bool)state["capabilities"]![capability]!;

    private static async Task<string?> NotesStatusAsync(HostFixture fixture, string path, string token)
    {
        using var response = await fixture.GetAsync(path, token);
        return (string?)(await HostFixture.JsonAsync(response))["notesStatus"];
    }
}
