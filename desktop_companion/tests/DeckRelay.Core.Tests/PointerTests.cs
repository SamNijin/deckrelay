using DeckRelay.Core.Navigation;
using DeckRelay.Core.Pointer;

namespace DeckRelay.Core.Tests;

public class PointerTests
{
    private static readonly SlidePoint Center = new(0.5, 0.5);

    [Theory]
    [InlineData(0, 0, true)]
    [InlineData(1, 1, true)]
    [InlineData(-0.01, 0.5, false)]
    [InlineData(0.5, 1.01, false)]
    [InlineData(double.NaN, 0.5, false)]
    [InlineData(0.5, double.PositiveInfinity, false)]
    public async Task TC_F_014_01_Only_places_on_the_slide_are_shown(double x, double y, bool shown)
    {
        await using var fixture = await StartAsync();
        using var pointer = new PointerService(fixture.Coordinator);
        Assert.Equal(shown, Move(fixture, pointer, new SlidePoint(x, y)));
        Assert.Equal(shown ? new SlidePoint(x, y) : null, pointer.Current);
    }

    [Fact]
    public async Task TC_F_014_01_Viewers_stale_slides_and_unsupported_shows_are_refused()
    {
        await using var fixture = await StartAsync();
        using var pointer = new PointerService(fixture.Coordinator);
        fixture.Coordinator.Access.Add("viewer", "Viewer phone");
        fixture.Coordinator.Access.SetConnected("viewer", true);
        var session = fixture.Snapshot.SessionId!;
        Assert.False(pointer.Move("viewer", session, "slide-3", Center));
        Assert.False(pointer.Move("client", session, "slide-2", Center));
        Assert.False(pointer.Move("client", "old", "slide-3", Center));

        fixture.Adapter.SetPointerSupported(false);
        await fixture.RefreshAsync();
        Assert.False(Move(fixture, pointer, Center));
        Assert.Null(pointer.Current);
    }

    [Fact]
    public async Task TC_F_014_01_Too_many_moves_are_refused_but_stop_always_works()
    {
        var time = new StepTime();
        await using var fixture = await StartAsync(time);
        using var pointer = new PointerService(fixture.Coordinator, time);
        for (var move = 0; move < PointerService.MaxMovesPerSecond; move++)
        {
            Assert.True(Move(fixture, pointer, Center));
        }

        Assert.False(Move(fixture, pointer, Center));
        pointer.Stop("client");
        Assert.Null(pointer.Current);
        time.Advance(TimeSpan.FromSeconds(1));
        Assert.True(Move(fixture, pointer, Center));
    }

    [Fact]
    public async Task TC_F_014_02_Slide_change_blackout_show_end_and_revoke_clear_the_pointer()
    {
        await using var fixture = await StartAsync();
        using var pointer = new PointerService(fixture.Coordinator);
        async Task ClearsAsync(Func<Task> change)
        {
            Assert.True(Move(fixture, pointer, Center));
            await change();
            Assert.Null(pointer.Current);
        }

        await ClearsAsync(() => fixture.SendAsync(PresenterAction.Next));
        await ClearsAsync(() => fixture.SendAsync(PresenterAction.Blackout));
        await fixture.SendAsync(PresenterAction.Resume);
        await ClearsAsync(() =>
        {
            fixture.Coordinator.Access.SetConnected("client", false);
            return Task.CompletedTask;
        });
        fixture.Coordinator.Access.SetConnected("client", true);
        await ClearsAsync(() =>
        {
            fixture.Adapter.EndShow();
            return fixture.RefreshAsync();
        });
    }

    [Fact]
    public async Task TC_F_014_02_A_silent_phone_loses_the_pointer()
    {
        var time = new StepTime();
        await using var fixture = await StartAsync(time);
        using var pointer = new PointerService(fixture.Coordinator, time);
        Move(fixture, pointer, Center);
        time.Advance(PointerService.SilenceLimit - TimeSpan.FromMilliseconds(1));
        Assert.NotNull(pointer.Current);
        time.Advance(TimeSpan.FromMilliseconds(1));
        Assert.Null(pointer.Current);
    }

    private static async Task<CoordinatorFixture> StartAsync(TimeProvider? time = null)
    {
        var fixture = new CoordinatorFixture(time: time);
        await fixture.PresentAsync(3);
        fixture.Coordinator.Access.SetConnected("client", true);
        return fixture;
    }

    private static bool Move(CoordinatorFixture fixture, PointerService pointer, SlidePoint point) =>
        pointer.Move("client", fixture.Snapshot.SessionId!, fixture.Snapshot.Current!.SlideId, point);

    /// <summary>Moves only when told to and fires the timers that became due.</summary>
    private sealed class StepTime : TimeProvider
    {
        private readonly List<StepTimer> _timers = [];
        private long _now;

        public override long TimestampFrequency => TimeSpan.TicksPerSecond;

        public override long GetTimestamp() => _now;

        public void Advance(TimeSpan amount)
        {
            _now += amount.Ticks;
            foreach (var timer in _timers.ToArray())
            {
                timer.FireIfDue(_now);
            }
        }

        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
        {
            var timer = new StepTimer(this, callback, state);
            timer.Change(dueTime, period);
            _timers.Add(timer);
            return timer;
        }

        private sealed class StepTimer(StepTime time, TimerCallback callback, object? state) : ITimer
        {
            private long? _due;

            public bool Change(TimeSpan dueTime, TimeSpan period)
            {
                _due = dueTime == Timeout.InfiniteTimeSpan ? null : time._now + dueTime.Ticks;
                return true;
            }

            public void FireIfDue(long now)
            {
                if (_due <= now)
                {
                    _due = null;
                    callback(state);
                }
            }

            public void Dispose() => _due = null;

            public ValueTask DisposeAsync()
            {
                Dispose();
                return ValueTask.CompletedTask;
            }
        }
    }
}
