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

        foreach (var (action, slideId) in new[] { ("next", null), ("previous", null), ("goto_slide", "slide-6"), ("blackout", null), ("resume", null) })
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
    public async Task Revoking_one_device_leaves_the_other_connected()
    {
        await using var fixture = await HostFixture.StartPresentingAsync();
        var token = await fixture.PairAnotherAsync();
        using var first = await fixture.ConnectAsync();
        using var second = await fixture.ConnectAsync(token);
        await second.WaitForSlideAsync("slide-1");

        fixture.Host.Pairing.Revoke(fixture.Host.Coordinator.Access.Clients[1].ClientId);
        await second.WaitForCloseAsync();
        Assert.Equal(4401, second.CloseCode);
        using var refused = await fixture.GetAsync("/api/v1/session", token);
        Assert.Equal(HttpStatusCode.Unauthorized, refused.StatusCode);

        await first.SendCommandAsync("go", fixture.Snapshot, "next");
        Assert.True((bool)(await first.WaitForAckAsync("go"))["ok"]!);
    }

    private static string? Role(JsonNode? state) => (string?)state?["role"];

    private static bool Can(JsonNode state, string capability) => (bool)state["capabilities"]![capability]!;

    private static async Task<string?> NotesStatusAsync(HostFixture fixture, string path, string token)
    {
        using var response = await fixture.GetAsync(path, token);
        return (string?)(await HostFixture.JsonAsync(response))["notesStatus"];
    }
}
