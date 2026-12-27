using DeckRelay.Core.Adapters;
using DeckRelay.Core.Session;
using DeckRelay.Core.Timer;
using DeckRelay.Mock;

namespace DeckRelay.Core.Tests;

public class SessionTests
{
    [Fact]
    public async Task TC_F_002_01_Hidden_slides_are_excluded_but_deck_indexes_are_kept()
    {
        await using var fixture = new CoordinatorFixture();
        await fixture.PresentAsync(5);

        var snapshot = fixture.Snapshot;
        Assert.Equal(18, snapshot.Slides.Slides.Count);
        Assert.Equal(("slide-5", 5, 4), (snapshot.Current!.SlideId, snapshot.Current.DeckIndex, snapshot.Current.Order));
        Assert.Equal("slide-3", snapshot.Previous!.SlideId);
        Assert.Equal("slide-6", snapshot.Next!.SlideId);
    }

    [Fact]
    public async Task TC_F_002_01_Unsupported_show_disables_capabilities_and_clears_identity()
    {
        await using var fixture = new CoordinatorFixture();
        await fixture.PresentAsync();
        fixture.Adapter.MarkUnsupported("custom_show");
        await fixture.RefreshAsync();

        var snapshot = fixture.Snapshot;
        Assert.Equal((SessionStatus.Unsupported, "custom_show"), (snapshot.Status, snapshot.Reason));
        Assert.Equal(AdapterCapabilities.None, snapshot.Capabilities);
        Assert.Null(snapshot.SessionId);
        Assert.Null(snapshot.Current);
        Assert.Null(snapshot.Timer);
    }

    [Fact]
    public async Task Hidden_current_slide_pauses_control_and_returning_resumes_the_same_session()
    {
        await using var fixture = new CoordinatorFixture();
        await fixture.PresentAsync(3);
        await fixture.Coordinator.SetNotesSharingAsync(true, CoordinatorFixture.Token);
        var before = fixture.Snapshot;

        fixture.Adapter.NavigateExternally(4);
        await fixture.RefreshAsync();
        Assert.Equal((SessionStatus.Unsupported, "current_slide_hidden"), (fixture.Snapshot.Status, fixture.Snapshot.Reason));
        Assert.False(fixture.Snapshot.SpeakerNotesEnabled);

        fixture.Adapter.NavigateExternally(5);
        await fixture.RefreshAsync();
        Assert.Equal(before.SessionId, fixture.Snapshot.SessionId);
        Assert.Equal(before.Timer, fixture.Snapshot.Timer);
        Assert.True(fixture.Snapshot.SpeakerNotesEnabled);
    }

    [Fact]
    public async Task TC_F_002_02_Each_show_gets_a_new_session_and_revisions_only_grow()
    {
        await using var fixture = new CoordinatorFixture();
        await fixture.RefreshAsync();
        await fixture.PresentAsync();
        var first = fixture.Snapshot;
        fixture.Adapter.EndShow();
        await fixture.RefreshAsync();
        Assert.Equal((SessionStatus.Waiting, 0), (fixture.Snapshot.Status, fixture.Snapshot.DeckRevision));

        // The same file again is still a different show.
        await fixture.PresentAsync();
        var second = fixture.Snapshot;
        await fixture.PresentAsync(deck: SyntheticDeck.Standard);
        var replaced = fixture.Snapshot;

        Assert.Equal(3, new[] { first.SessionId, second.SessionId, replaced.SessionId }.Distinct().Count());
        Assert.Equal(1, replaced.DeckRevision);
        var revisions = fixture.Published.Select(snapshot => snapshot.Revision).ToArray();
        Assert.Equal(revisions.Order().Distinct(), revisions);
    }

    [Fact]
    public async Task TC_F_002_02_Deck_edits_raise_the_deck_revision_and_keep_the_session()
    {
        await using var fixture = new CoordinatorFixture();
        await fixture.PresentAsync();
        var session = fixture.Snapshot.SessionId;

        fixture.Adapter.EditDeck(deck => deck with { Slides = [.. deck.Slides.Take(10)] });
        await fixture.RefreshAsync();
        Assert.Equal((session, 2), (fixture.Snapshot.SessionId, fixture.Snapshot.DeckRevision));

        fixture.Adapter.ChangeContent();
        await fixture.RefreshAsync();
        Assert.Equal(3, fixture.Snapshot.DeckRevision);

        await fixture.Coordinator.RescanDeckAsync(CoordinatorFixture.Token);
        Assert.Equal(4, fixture.Snapshot.DeckRevision);
    }

    [Fact]
    public async Task Unchanged_reads_publish_nothing()
    {
        await using var fixture = new CoordinatorFixture();
        await fixture.PresentAsync();
        var count = fixture.Published.Count;
        await fixture.RefreshAsync();
        await fixture.RefreshAsync();
        Assert.Equal(count, fixture.Published.Count);
    }

    [Fact]
    public async Task Brief_busy_period_keeps_the_session_and_a_long_one_reports_unavailable()
    {
        await using var fixture = new CoordinatorFixture();
        await fixture.PresentAsync();
        var session = fixture.Snapshot.SessionId;
        var failures = new List<Exception>();
        fixture.Coordinator.ReadFailed += failures.Add;

        fixture.Adapter.Fault = AdapterFailure.Busy;
        await fixture.RefreshAsync();
        await fixture.RefreshAsync();
        Assert.Equal(SessionStatus.Presenting, fixture.Snapshot.Status);
        await fixture.RefreshAsync();
        Assert.Equal((SessionStatus.Unavailable, "presentation_app_busy"), (fixture.Snapshot.Status, fixture.Snapshot.Reason));
        await fixture.RefreshAsync();
        Assert.Single(failures);

        fixture.Adapter.Fault = null;
        await fixture.RefreshAsync();
        Assert.Equal(session, fixture.Snapshot.SessionId);
    }

    [Fact]
    public async Task TC_F_009_01_Anchor_tells_an_observed_start_from_a_late_attachment()
    {
        var time = new ManualTime();
        await using var attached = new CoordinatorFixture(time: time);
        await attached.PresentAsync(7);
        Assert.Equal(new TimerAnchor(time.GetUtcNow(), TimerAnchorKind.AttachedToExistingShow), attached.Snapshot.Timer);

        await using var observed = new CoordinatorFixture(time: time);
        await observed.RefreshAsync();
        await observed.PresentAsync();
        var anchor = observed.Snapshot.Timer;
        Assert.Equal(TimerAnchorKind.ShowBegin, anchor!.Kind);

        time.Advance(TimeSpan.FromMinutes(3));
        observed.Adapter.NavigateExternally(2);
        await observed.RefreshAsync();
        Assert.Equal(anchor, observed.Snapshot.Timer);
    }

    [Fact]
    public async Task External_navigation_reaches_the_snapshot_without_a_refresh_call()
    {
        await using var fixture = new CoordinatorFixture();
        fixture.Adapter.StartShow(SyntheticDeck.Widescreen);
        await fixture.Coordinator.StartAsync(CoordinatorFixture.Token);
        var seen = new TaskCompletionSource();
        fixture.Coordinator.SnapshotChanged += snapshot =>
        {
            if (snapshot.Current?.SlideId == "slide-9")
            {
                seen.TrySetResult();
            }
        };
        fixture.Adapter.NavigateExternally(9);
        await seen.Task.WaitAsync(TimeSpan.FromSeconds(5));
    }

    private sealed class ManualTime : TimeProvider
    {
        private DateTimeOffset _now = new(2026, 1, 1, 9, 0, 0, TimeSpan.Zero);

        public override DateTimeOffset GetUtcNow() => _now;

        public void Advance(TimeSpan amount) => _now += amount;
    }
}
