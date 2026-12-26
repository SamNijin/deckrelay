using DeckRelay.Core.Adapters;
using DeckRelay.Core.Authorization;
using DeckRelay.Core.Navigation;
using DeckRelay.Core.Notes;

namespace DeckRelay.Core.Tests;

public class AuthorizationTests
{
    [Fact]
    public void First_client_presents_and_nobody_inherits_control()
    {
        var access = new AccessRegister();
        Assert.Equal(ClientRole.Presenter, access.Add("a", "A").Role);
        Assert.Equal(ClientRole.Viewer, access.Add("b", "B").Role);
        Assert.True(access.Remove("a"));
        Assert.False(access.Remove("a"));
        Assert.Equal(ClientRole.Viewer, Assert.Single(access.Clients).Role);
        Assert.Equal(ClientRole.Presenter, access.Add("c", "C").Role);
    }

    [Theory]
    [InlineData(PresenterAction.Next, null)]
    [InlineData(PresenterAction.Previous, null)]
    [InlineData(PresenterAction.GotoSlide, "slide-6")]
    [InlineData(PresenterAction.Blackout, null)]
    [InlineData(PresenterAction.Resume, null)]
    public async Task TC_F_017_01_Viewers_and_unknown_clients_cannot_command(PresenterAction action, string? slideId)
    {
        await using var fixture = new CoordinatorFixture();
        await fixture.PresentAsync(3);
        fixture.Coordinator.Access.Add("viewer", "Viewer phone");
        foreach (var client in new[] { "viewer", "stranger" })
        {
            var result = await fixture.Coordinator.ExecuteAsync(client, fixture.Command(action, slideId), CoordinatorFixture.Token);
            Assert.Equal(ErrorCode.Forbidden, result.Error!.Code);
        }

        Assert.Equal((0, 0), (fixture.Adapter.NavigationCount, fixture.Adapter.BlackoutCount));
    }

    [Fact]
    public async Task TC_F_017_01_Viewers_read_notes_only_when_granted_and_shared()
    {
        await using var fixture = new CoordinatorFixture();
        var notes = new NotesService(fixture.Coordinator, fixture.Adapter);
        var access = fixture.Coordinator.Access;
        access.Add("viewer", "Viewer phone");
        await fixture.PresentAsync();
        async Task<NotesStatus> ReadAsync(string client) => (await notes.GetAsync(
            client, fixture.Snapshot.SessionId!, "slide-1", fixture.Snapshot.DeckRevision, CoordinatorFixture.Token)).Status;

        access.SetNotesGranted("viewer", true);
        Assert.Equal(NotesStatus.Disabled, await ReadAsync("viewer"));
        await fixture.Coordinator.SetNotesSharingAsync(true, CoordinatorFixture.Token);
        Assert.Equal(NotesStatus.Available, await ReadAsync("viewer"));
        Assert.Equal(NotesStatus.Disabled, await ReadAsync("stranger"));

        // Withdrawing the grant while the engine is reading withholds the text.
        var release = new TaskCompletionSource();
        fixture.Adapter.BeforeNotesReturn = () => release.Task;
        var pending = ReadAsync("viewer");
        access.SetNotesGranted("viewer", false);
        release.SetResult();
        Assert.Equal(NotesStatus.Disabled, await pending);
    }

    [Fact]
    public async Task TC_F_017_02_Transfer_waits_for_the_running_command_and_stops_queued_ones()
    {
        await using var fixture = new CoordinatorFixture();
        fixture.Coordinator.Access.Add("second", "Second phone");
        await fixture.PresentAsync(3);
        fixture.Adapter.NavigationDelay = TimeSpan.FromMilliseconds(50);

        var running = fixture.SendAsync(PresenterAction.Next);
        var transfer = fixture.Coordinator.TransferControlAsync("second", CoordinatorFixture.Token);
        Assert.False(transfer.IsCompleted);
        Assert.True((await running).Ok);
        Assert.True(await transfer);

        Assert.Equal(ErrorCode.Forbidden, (await fixture.SendAsync(PresenterAction.Next)).Error!.Code);
        Assert.Equal(1, fixture.Adapter.NavigationCount);
        var next = fixture.Command(PresenterAction.Next);
        Assert.True((await fixture.Coordinator.ExecuteAsync("second", next, CoordinatorFixture.Token)).Ok);
    }

    [Fact]
    public async Task TC_F_017_02_Concurrent_transfers_leave_exactly_one_presenter()
    {
        await using var fixture = new CoordinatorFixture();
        var access = fixture.Coordinator.Access;
        access.Add("b", "B");
        access.Add("c", "C");
        await Task.WhenAll(Enumerable.Range(0, 60).Select(index => Task.Run(() =>
            fixture.Coordinator.TransferControlAsync(new[] { "client", "b", "c" }[index % 3], CoordinatorFixture.Token))));
        Assert.Single(access.Clients, client => client.CanControl);

        var before = access.Clients;
        Assert.False(await fixture.Coordinator.TransferControlAsync("gone", CoordinatorFixture.Token));
        Assert.Equal(before, access.Clients);
    }
}
