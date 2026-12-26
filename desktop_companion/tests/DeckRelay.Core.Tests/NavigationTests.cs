using DeckRelay.Core.Adapters;
using DeckRelay.Core.Navigation;
using DeckRelay.Core.Session;

namespace DeckRelay.Core.Tests;

public class NavigationTests
{
    [Fact]
    public async Task TC_F_006_01_Next_and_previous_skip_hidden_slides()
    {
        await using var fixture = new CoordinatorFixture();
        await fixture.PresentAsync(3);

        Assert.True((await fixture.SendAsync(PresenterAction.Next)).Ok);
        Assert.Equal("slide-5", fixture.Snapshot.Current!.SlideId);
        Assert.True((await fixture.SendAsync(PresenterAction.Previous)).Ok);
        Assert.Equal("slide-3", fixture.Snapshot.Current!.SlideId);
    }

    [Theory]
    [InlineData(1, PresenterAction.Previous)]
    [InlineData(20, PresenterAction.Next)]
    public async Task TC_F_006_01_Boundaries_are_rejected_without_ending_the_show(int start, PresenterAction action)
    {
        await using var fixture = new CoordinatorFixture();
        await fixture.PresentAsync(start);

        Assert.Equal(ErrorCode.AtBoundary, (await fixture.SendAsync(action)).Error!.Code);
        await fixture.RefreshAsync();
        Assert.Equal((SessionStatus.Presenting, start), (fixture.Snapshot.Status, fixture.Snapshot.Current!.DeckIndex));
        Assert.Equal(0, fixture.Adapter.NavigationCount);
    }

    [Fact]
    public async Task TC_F_006_01_Stale_revision_and_session_are_rejected()
    {
        await using var fixture = new CoordinatorFixture();
        await fixture.PresentAsync();
        var stale = fixture.Command(PresenterAction.Next);
        fixture.Adapter.NavigateExternally(8);
        await fixture.RefreshAsync();
        var result = await fixture.Coordinator.ExecuteAsync("client", stale, CoordinatorFixture.Token);
        Assert.Equal((ErrorCode.StaleRevision, fixture.Snapshot.Revision), (result.Error!.Code, result.StateRevision));

        var old = fixture.Command(PresenterAction.Next);
        await fixture.PresentAsync();
        result = await fixture.Coordinator.ExecuteAsync("client", old, CoordinatorFixture.Token);
        Assert.Equal(ErrorCode.StaleSession, result.Error!.Code);
        Assert.Equal(0, fixture.Adapter.NavigationCount);
    }

    [Fact]
    public async Task TC_F_006_01_Duplicate_request_moves_once_and_repeats_its_first_result()
    {
        await using var fixture = new CoordinatorFixture();
        await fixture.PresentAsync();
        var command = fixture.Command(PresenterAction.Next);
        var results = await Task.WhenAll(Enumerable.Range(0, 5)
            .Select(_ => fixture.Coordinator.ExecuteAsync("client", command, CoordinatorFixture.Token)));

        Assert.All(results, result => Assert.Equal(results[0], result));
        Assert.True(results[0].Ok);
        Assert.Equal(1, fixture.Adapter.NavigationCount);
    }

    [Fact]
    public async Task TC_F_006_02_Rapid_taps_from_one_state_move_at_most_once()
    {
        await using var fixture = new CoordinatorFixture();
        await fixture.PresentAsync();
        var commands = Enumerable.Range(0, 8).Select(_ => fixture.Command(PresenterAction.Next)).ToArray();
        var results = await Task.WhenAll(commands
            .Select(command => fixture.Coordinator.ExecuteAsync("client", command, CoordinatorFixture.Token)));

        Assert.Single(results, result => result.Ok);
        Assert.Equal(7, results.Count(result => result.Error?.Code == ErrorCode.StaleRevision));
        Assert.Equal("slide-2", fixture.Snapshot.Current!.SlideId);
    }

    [Theory]
    [InlineData("slide-4")]
    [InlineData("slide-99")]
    [InlineData(null)]
    public async Task TC_F_007_02_Goto_rejects_hidden_unknown_and_missing_slides(string? slideId)
    {
        await using var fixture = new CoordinatorFixture();
        await fixture.PresentAsync();
        Assert.Equal(ErrorCode.InvalidSlide, (await fixture.SendAsync(PresenterAction.GotoSlide, slideId)).Error!.Code);
    }

    [Fact]
    public async Task TC_F_007_02_Goto_uses_the_original_deck_index()
    {
        await using var fixture = new CoordinatorFixture();
        await fixture.PresentAsync();
        Assert.True((await fixture.SendAsync(PresenterAction.GotoSlide, "slide-12")).Ok);
        Assert.Equal((12, 10), (fixture.Snapshot.Current!.DeckIndex, fixture.Snapshot.Current.Order));
    }

    [Fact]
    public async Task Unconfirmed_move_is_an_error_and_state_stays_real()
    {
        await using var fixture = new CoordinatorFixture();
        await fixture.PresentAsync();
        fixture.Adapter.IgnoreCommands = true;

        Assert.Equal(ErrorCode.CommandFailed, (await fixture.SendAsync(PresenterAction.Next)).Error!.Code);
        Assert.Equal("slide-1", fixture.Snapshot.Current!.SlideId);
        Assert.Equal(1, fixture.Adapter.NavigationCount);
    }

    [Fact]
    public async Task Timeout_rereads_reality_and_never_retries()
    {
        await using var fixture = new CoordinatorFixture(new CoordinatorOptions
        {
            AdapterTimeout = TimeSpan.FromMilliseconds(50),
        });
        await fixture.PresentAsync();
        fixture.Adapter.NavigationDelay = TimeSpan.FromSeconds(30);

        Assert.Equal(ErrorCode.CommandFailed, (await fixture.SendAsync(PresenterAction.Next)).Error!.Code);
        Assert.Equal(0, fixture.Adapter.NavigationCount);
    }

    [Fact]
    public async Task Busy_engine_is_reported_as_busy()
    {
        await using var fixture = new CoordinatorFixture();
        await fixture.PresentAsync();
        fixture.Adapter.Fault = AdapterFailure.Busy;
        Assert.Equal(ErrorCode.Busy, (await fixture.SendAsync(PresenterAction.Next)).Error!.Code);
    }

    [Fact]
    public async Task Unsupported_and_waiting_states_reject_commands()
    {
        await using var fixture = new CoordinatorFixture();
        await fixture.RefreshAsync();
        Assert.Equal(ErrorCode.NoActiveSession, (await fixture.SendAsync(PresenterAction.Next)).Error!.Code);

        await fixture.PresentAsync();
        fixture.Adapter.MarkUnsupported("custom_show");
        await fixture.RefreshAsync();
        Assert.Equal(ErrorCode.UnsupportedSession, (await fixture.SendAsync(PresenterAction.Next)).Error!.Code);
    }
}
