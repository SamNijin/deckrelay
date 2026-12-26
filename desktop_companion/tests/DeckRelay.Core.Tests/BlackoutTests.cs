using DeckRelay.Core.Adapters;
using DeckRelay.Core.Navigation;

namespace DeckRelay.Core.Tests;

public class BlackoutTests
{
    [Fact]
    public async Task TC_F_016_01_Repeated_requests_change_the_screen_once_and_keep_the_slide()
    {
        await using var fixture = new CoordinatorFixture();
        await fixture.PresentAsync(3);
        var before = fixture.Snapshot;

        Assert.True((await fixture.SendAsync(PresenterAction.Blackout)).Ok);
        Assert.True((await fixture.SendAsync(PresenterAction.Blackout)).Ok);
        Assert.Equal(1, fixture.Adapter.BlackoutCount);
        Assert.True(fixture.Snapshot.IsBlackedOut);
        Assert.Equal(
            (before.SessionId, before.DeckRevision, before.Current),
            (fixture.Snapshot.SessionId, fixture.Snapshot.DeckRevision, fixture.Snapshot.Current));

        Assert.True((await fixture.SendAsync(PresenterAction.Resume)).Ok);
        Assert.True((await fixture.SendAsync(PresenterAction.Resume)).Ok);
        Assert.Equal(2, fixture.Adapter.BlackoutCount);
        Assert.Equal((false, before.Current), (fixture.Snapshot.IsBlackedOut, fixture.Snapshot.Current));
    }

    [Theory]
    [InlineData(PresenterAction.Next, null)]
    [InlineData(PresenterAction.Previous, null)]
    [InlineData(PresenterAction.GotoSlide, "slide-6")]
    public async Task TC_F_016_01_Slide_changes_are_refused_while_black(PresenterAction action, string? slideId)
    {
        await using var fixture = new CoordinatorFixture();
        await fixture.PresentAsync(3);
        await fixture.SendAsync(PresenterAction.Blackout);
        Assert.Equal(ErrorCode.BlackedOut, (await fixture.SendAsync(action, slideId)).Error!.Code);
        Assert.Equal(0, fixture.Adapter.NavigationCount);
    }

    [Fact]
    public async Task TC_F_016_01_State_follows_the_computer_and_ends_with_the_show()
    {
        await using var fixture = new CoordinatorFixture();
        await fixture.PresentAsync();
        fixture.Adapter.SetBlackoutExternally(true);
        await fixture.RefreshAsync();
        Assert.True(fixture.Snapshot.IsBlackedOut);

        await fixture.PresentAsync();
        Assert.False(fixture.Snapshot.IsBlackedOut);
    }

    [Fact]
    public async Task TC_F_016_02_Stale_unsupported_busy_and_unconfirmed_requests_fail()
    {
        await using var fixture = new CoordinatorFixture();
        await fixture.PresentAsync();
        var stale = fixture.Command(PresenterAction.Blackout);
        fixture.Adapter.NavigateExternally(3);
        await fixture.RefreshAsync();
        var result = await fixture.Coordinator.ExecuteAsync("client", stale, CoordinatorFixture.Token);
        Assert.Equal(ErrorCode.StaleRevision, result.Error!.Code);

        fixture.Adapter.IgnoreCommands = true;
        Assert.Equal(ErrorCode.CommandFailed, (await fixture.SendAsync(PresenterAction.Blackout)).Error!.Code);
        fixture.Adapter.IgnoreCommands = false;

        fixture.Adapter.Fault = AdapterFailure.Busy;
        Assert.Equal(ErrorCode.Busy, (await fixture.SendAsync(PresenterAction.Blackout)).Error!.Code);
        fixture.Adapter.Fault = null;

        fixture.Adapter.SetBlackoutSupported(false);
        await fixture.RefreshAsync();
        Assert.Equal(ErrorCode.UnsupportedSession, (await fixture.SendAsync(PresenterAction.Blackout)).Error!.Code);
        Assert.False(fixture.Snapshot.IsBlackedOut);
    }
}
