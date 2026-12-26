using DeckRelay.Core.Navigation;
using DeckRelay.Core.Timer;
using DeckRelay.Mock;

namespace DeckRelay.Core.Tests;

public class SharedTimerTests
{
    private static readonly DateTimeOffset Start = new(2026, 1, 1, 9, 0, 0, TimeSpan.Zero);

    [Fact]
    public void TC_F_019_01_Paused_time_does_not_count()
    {
        var timer = SharedTimer.StartAt(Start).Pause(At(5));
        Assert.Equal(TimeSpan.FromMinutes(5), timer.ElapsedAt(At(30)));
        Assert.Same(timer, timer.Pause(At(40)));
        timer = timer.Resume(At(60));
        Assert.Same(timer, timer.Resume(At(61)));
        Assert.Equal(TimeSpan.FromMinutes(7), timer.ElapsedAt(At(62)));

        timer = timer.Reset(At(62));
        Assert.Equal((TimeSpan.FromMinutes(1), true, true), (timer.ElapsedAt(At(63)), timer.IsRunning, timer.WasReset));
        timer = timer.Pause(At(63)).Reset(At(64));
        Assert.Equal((TimeSpan.Zero, false), (timer.ElapsedAt(At(90)), timer.IsRunning));
    }

    [Fact]
    public void TC_F_019_01_A_clock_set_back_never_shows_negative_time() =>
        Assert.Equal(TimeSpan.Zero, SharedTimer.StartAt(Start).ElapsedAt(At(-10)));

    [Fact]
    public async Task TC_F_019_01_Timer_commands_keep_the_slide_and_end_with_the_session()
    {
        await using var fixture = new CoordinatorFixture();
        await fixture.PresentAsync(3);
        var before = fixture.Snapshot;
        var set = fixture.Command(PresenterAction.TimerSet) with { Minutes = 20 };
        Assert.True((await fixture.Coordinator.ExecuteAsync("client", set, CoordinatorFixture.Token)).Ok);
        Assert.True((await fixture.SendAsync(PresenterAction.TimerPause)).Ok);
        Assert.Equal(before.Revision + 2, fixture.Snapshot.Revision);
        Assert.Equal((before.Current, before.SessionId), (fixture.Snapshot.Current, fixture.Snapshot.SessionId));

        // Reading the engine again, a slide change and a new viewer leave the timer alone.
        fixture.Adapter.NavigateExternally(5);
        await fixture.RefreshAsync();
        fixture.Coordinator.Access.Add("viewer", "Viewer phone");
        Assert.Equal((20, false), (fixture.Snapshot.SharedTimer!.Minutes, fixture.Snapshot.SharedTimer.IsRunning));
        Assert.Equal(0, fixture.Adapter.NavigationCount);

        await fixture.PresentAsync(1, SyntheticDeck.Standard);
        Assert.Equal((null, true), (fixture.Snapshot.SharedTimer!.Minutes, fixture.Snapshot.SharedTimer.IsRunning));
    }

    private static DateTimeOffset At(int minutes) => Start.AddMinutes(minutes);
}
