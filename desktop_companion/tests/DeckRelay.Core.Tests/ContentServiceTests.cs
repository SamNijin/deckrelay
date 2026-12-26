using System.Collections.Concurrent;
using DeckRelay.Core.Adapters;
using DeckRelay.Core.Notes;
using DeckRelay.Core.Preview;
using DeckRelay.Mock;

namespace DeckRelay.Core.Tests;

public class ContentServiceTests
{
    [Fact]
    public async Task TC_F_008_01_Notes_are_off_for_every_new_session()
    {
        await using var fixture = new CoordinatorFixture();
        var notes = new NotesService(fixture.Coordinator, fixture.Adapter);
        await fixture.PresentAsync();
        Assert.Equal(new NotesResult(NotesStatus.Disabled, null), await ReadAsync(fixture, notes, "slide-1"));

        await fixture.Coordinator.SetNotesSharingAsync(true, CoordinatorFixture.Token);
        Assert.StartsWith("Synthetic notes for slide 1.\n", (await ReadAsync(fixture, notes, "slide-1")).Text, StringComparison.Ordinal);
        Assert.Equal(new NotesResult(NotesStatus.Available, ""), await ReadAsync(fixture, notes, "slide-2"));

        await fixture.PresentAsync();
        Assert.Equal(NotesStatus.Disabled, (await ReadAsync(fixture, notes, "slide-1")).Status);
    }

    [Fact]
    public async Task TC_F_008_01_Notes_read_before_sharing_stopped_are_withheld()
    {
        await using var fixture = new CoordinatorFixture();
        var notes = new NotesService(fixture.Coordinator, fixture.Adapter);
        await fixture.PresentAsync();
        await fixture.Coordinator.SetNotesSharingAsync(true, CoordinatorFixture.Token);
        var release = new TaskCompletionSource();
        fixture.Adapter.BeforeNotesReturn = () => release.Task;

        var pending = ReadAsync(fixture, notes, "slide-1");
        await fixture.Coordinator.SetNotesSharingAsync(false, CoordinatorFixture.Token);
        release.SetResult();
        Assert.Equal(new NotesResult(NotesStatus.Disabled, null), await pending);
    }

    [Fact]
    public async Task TC_F_008_01_Notes_read_before_the_show_ended_are_withheld()
    {
        await using var fixture = new CoordinatorFixture();
        var notes = new NotesService(fixture.Coordinator, fixture.Adapter);
        await fixture.PresentAsync();
        await fixture.Coordinator.SetNotesSharingAsync(true, CoordinatorFixture.Token);
        var release = new TaskCompletionSource();
        fixture.Adapter.BeforeNotesReturn = () => release.Task;

        var pending = ReadAsync(fixture, notes, "slide-1");
        fixture.Adapter.EndShow();
        await fixture.RefreshAsync();
        release.SetResult();
        Assert.Equal(ErrorCode.NoActiveSession, (await Assert.ThrowsAsync<DomainException>(() => pending)).Error.Code);
    }

    [Fact]
    public async Task Notes_report_missing_support_and_transient_failure()
    {
        await using var fixture = new CoordinatorFixture();
        var notes = new NotesService(fixture.Coordinator, fixture.Adapter);
        await fixture.PresentAsync();
        await fixture.Coordinator.SetNotesSharingAsync(true, CoordinatorFixture.Token);
        fixture.Adapter.Fault = AdapterFailure.Busy;
        Assert.Equal(NotesStatus.Unavailable, (await ReadAsync(fixture, notes, "slide-1")).Status);

        fixture.Adapter.Fault = null;
        fixture.Adapter.SetNotesSupported(false);
        await fixture.RefreshAsync();
        Assert.Equal(NotesStatus.NotSupported, (await ReadAsync(fixture, notes, "slide-1")).Status);
    }

    [Fact]
    public async Task TC_F_005_01_Images_are_keyed_by_deck_revision_and_evicted_with_the_session()
    {
        await using var fixture = new CoordinatorFixture();
        var store = new FakeStore();
        using var previews = new PreviewService(fixture.Coordinator, fixture.Adapter, store);
        await fixture.PresentAsync();
        var session = fixture.Snapshot.SessionId!;

        var first = await previews.GetAsync(session, "slide-6", 1, CoordinatorFixture.Token);
        Assert.Same(first, await previews.GetAsync(session, "slide-6", 1, CoordinatorFixture.Token));

        fixture.Adapter.ChangeContent();
        await fixture.RefreshAsync();
        var stale = await Assert.ThrowsAsync<DomainException>(
            () => previews.GetAsync(session, "slide-6", 1, CoordinatorFixture.Token));
        Assert.Equal(ErrorCode.StaleRevision, stale.Error.Code);
        Assert.DoesNotContain(store.Items.Keys, key => key.DeckRevision == 1);

        fixture.Adapter.EndShow();
        await fixture.RefreshAsync();
        Assert.Empty(store.Items);
    }

    [Fact]
    public async Task Slow_export_does_not_delay_navigation()
    {
        await using var fixture = new CoordinatorFixture();
        var release = new TaskCompletionSource();
        fixture.Adapter.BeforePreviewReturn = () => release.Task;
        using var previews = new PreviewService(fixture.Coordinator, fixture.Adapter, new FakeStore());
        await fixture.PresentAsync();
        var image = previews.GetAsync(fixture.Snapshot.SessionId!, "slide-1", 1, CoordinatorFixture.Token);

        var result = await fixture.SendAsync(Navigation.PresenterAction.Next).WaitAsync(TimeSpan.FromSeconds(5));
        Assert.True(result.Ok);
        Assert.False(image.IsCompleted);
        release.SetResult();
        Assert.Equal("image/png", (await image).ContentType);
    }

    private static Task<NotesResult> ReadAsync(CoordinatorFixture fixture, NotesService notes, string slideId) =>
        notes.GetAsync("client", fixture.Snapshot.SessionId!, slideId, fixture.Snapshot.DeckRevision, CoordinatorFixture.Token);

    private sealed class FakeStore : IPreviewStore
    {
        public ConcurrentDictionary<PreviewKey, StoredPreview> Items { get; } = new();

        public StoredPreview? Find(PreviewKey key) => Items.GetValueOrDefault(key);

        public void Add(PreviewKey key, StoredPreview preview) => Items[key] = preview;

        public void RetainOnly(string? sessionId, int deckRevision)
        {
            foreach (var key in Items.Keys.Where(key => key.SessionId != sessionId || key.DeckRevision != deckRevision))
            {
                Items.TryRemove(key, out _);
            }
        }
    }
}
