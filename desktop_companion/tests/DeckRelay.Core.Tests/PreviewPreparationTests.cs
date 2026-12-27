using DeckRelay.Core.Adapters;
using DeckRelay.Core.Navigation;
using DeckRelay.Core.Preview;
using DeckRelay.Core.Session;

namespace DeckRelay.Core.Tests;

/// <summary>Which images PowerPoint is asked for, and in which order.</summary>
public sealed class PreviewPreparationTests : IAsyncLifetime
{
    private static readonly PreviewOptions Fast = new() { QuietTime = TimeSpan.Zero, MinimumPause = TimeSpan.Zero };

    private readonly RecordingAdapter _adapter = new();
    private readonly SessionCoordinator _coordinator;
    private readonly Store _store = new();

    public PreviewPreparationTests() => _coordinator = new SessionCoordinator(_adapter);

    private string Session => _coordinator.Snapshot.SessionId!;

    public Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync() => await _coordinator.DisposeAsync();

    [Fact]
    public async Task TC_F_005_04_Current_and_neighbors_come_first_and_the_deck_waits_for_a_device()
    {
        using var previews = new PreviewService(_coordinator, _adapter, _store, Fast);
        await ShowAsync(5);
        await _adapter.WaitForAsync(5);
        await Task.Delay(50);
        Assert.Equal(["s5", "s6", "s4", "s7", "s8"], _adapter.Started);

        ConnectPhone();
        await _adapter.WaitForAsync(10);
        Assert.Equal(["s9", "s10", "s3", "s2", "s1"], _adapter.Started.Skip(5));
    }

    [Fact]
    public async Task TC_F_005_04_An_image_nobody_waits_for_anymore_is_kept()
    {
        using var previews = new PreviewService(_coordinator, _adapter, _store, Fast);
        var release = _adapter.Hold("s1");
        await ShowAsync(1);
        using var leaving = new CancellationTokenSource();
        var request = previews.GetAsync(Session, "s1", 1, leaving.Token);
        await leaving.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => request);
        await ShowAsync(2);
        release.SetResult();

        await previews.GetAsync(Session, "s1", 1, default);
        Assert.Single(_adapter.Started, id => id == "s1");
    }

    [Fact]
    public async Task TC_F_005_04_The_slide_on_screen_overtakes_other_requests()
    {
        using var previews = new PreviewService(_coordinator, _adapter, _store, Fast);
        var release = _adapter.Hold("s1");
        await ShowAsync(1);
        await _adapter.WaitForAsync(1);
        var others = new[] { "s8", "s9" }.Select(id => previews.GetAsync(Session, id, 1, default)).ToArray();
        await ShowAsync(5);
        var current = previews.GetAsync(Session, "s5", 1, default);
        release.SetResult();

        await Task.WhenAll(others.Append(current));
        Assert.Equal(["s1", "s5", "s8", "s9"], _adapter.Started.Take(4));
    }

    [Fact]
    public async Task TC_F_005_04_A_failing_slide_is_not_repeated_and_does_not_stop_the_others()
    {
        _adapter.Failing = "s2";
        using var previews = new PreviewService(_coordinator, _adapter, _store, Fast);
        ConnectPhone();
        PreviewStatistics? ready = null;
        var done = new TaskCompletionSource();
        previews.DeckReady += images =>
        {
            ready = images;
            done.TrySetResult();
        };
        await ShowAsync(1);
        await done.Task.WaitAsync(TimeSpan.FromSeconds(5));

        Assert.Equal(9, ready!.Count);
        Assert.InRange(_adapter.Started.Count(id => id == "s2"), 1, 2);
        var failure = await Assert.ThrowsAsync<DomainException>(() => previews.GetAsync(Session, "s2", 1, default));
        Assert.Equal(ErrorCode.PreviewUnavailable, failure.Error.Code);
    }

    [Fact]
    public async Task TC_F_005_04_The_deck_stops_at_its_size_limit()
    {
        using var previews = new PreviewService(_coordinator, _adapter, _store, Fast with { DeckBudgetBytes = 6 });
        ConnectPhone();
        var done = new TaskCompletionSource();
        previews.DeckReady += _ => done.TrySetResult();
        await ShowAsync(1);
        await done.Task.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Equal(6, _adapter.Started.Count);
    }

    [Fact]
    public async Task TC_F_005_04_The_rest_of_the_deck_waits_until_the_presenter_pauses()
    {
        using var previews = new PreviewService(_coordinator, _adapter, _store, Fast with { QuietTime = TimeSpan.FromMinutes(1) });
        ConnectPhone();
        await ShowAsync(1);
        await _adapter.WaitForAsync(4);
        await Task.Delay(50);
        Assert.Equal(["s1", "s2", "s3", "s4"], _adapter.Started);
    }

    [Fact]
    public async Task TC_F_005_04_Images_are_compacted_before_they_are_stored()
    {
        var options = Fast with { Compact = _ => new PreviewImage([1, 2], "image/jpeg") };
        using var previews = new PreviewService(_coordinator, _adapter, _store, options);
        await ShowAsync(1);
        var image = await previews.GetAsync(Session, "s1", 1, default);
        Assert.Equal(("image/jpeg", 2), (image.ContentType, image.Content.Length));
    }

    private void ConnectPhone()
    {
        _coordinator.Access.Add("phone", "Phone");
        _coordinator.Access.SetConnected("phone", true);
    }

    private Task ShowAsync(int slide)
    {
        _adapter.Current = slide;
        return _coordinator.RefreshAsync(default);
    }

    private sealed class Store : IPreviewStore
    {
        private readonly System.Collections.Concurrent.ConcurrentDictionary<PreviewKey, StoredPreview> _items = new();

        public StoredPreview? Find(PreviewKey key) => _items.GetValueOrDefault(key);

        public void Add(PreviewKey key, StoredPreview preview) => _items[key] = preview;

        public void RetainOnly(string? sessionId, int deckRevision)
        {
            foreach (var key in _items.Keys.Where(key => key.SessionId != sessionId || key.DeckRevision != deckRevision))
            {
                _items.TryRemove(key, out _);
            }
        }
    }

    /// <summary>Ten one-byte slides, s1 to s10.</summary>
    private sealed class RecordingAdapter : IPresentationAdapter
    {
        private readonly Lock _lock = new();
        private readonly List<string> _started = [];
        private readonly Dictionary<string, TaskCompletionSource> _held = [];

        public event Action? Changed
        {
            add { }
            remove { }
        }

        public bool IsSynthetic => true;

        public int Current { get; set; } = 1;

        public string? Failing { get; set; }

        public IReadOnlyList<string> Started
        {
            get
            {
                lock (_lock)
                {
                    return [.. _started];
                }
            }
        }

        public TaskCompletionSource Hold(string slideId) =>
            _held[slideId] = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        public async Task WaitForAsync(int count)
        {
            var limit = DateTime.UtcNow.AddSeconds(5);
            while (Started.Count < count && DateTime.UtcNow < limit)
            {
                await Task.Delay(5);
            }

            Assert.True(Started.Count >= count, $"Only {Started.Count} of {count} exports started.");
        }

        public Task<AdapterReading> ReadAsync(CancellationToken cancellationToken) => Task.FromResult(new AdapterReading
        {
            Status = AdapterStatus.Presenting,
            ShowKey = "show",
            PresentationName = "Deck",
            Slides = [.. Enumerable.Range(1, 10).Select(index => new AdapterSlide($"s{index}", index, false, null))],
            CurrentSlideId = $"s{Current}",
            Capabilities = new AdapterCapabilities(true, true, false, false, false, false),
        });

        public async Task<PreviewImage> ExportPreviewAsync(string showKey, string slideId, int maxLongEdge, CancellationToken cancellationToken)
        {
            lock (_lock)
            {
                _started.Add(slideId);
            }

            if (_held.TryGetValue(slideId, out var held))
            {
                await held.Task;
            }

            return slideId == Failing
                ? throw new AdapterException(AdapterFailure.Failed, "Cannot draw this slide.")
                : new PreviewImage([1], "image/png");
        }

        public Task NavigateAsync(string showKey, int deckIndex, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task SetBlackoutAsync(string showKey, bool blackout, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<string> GetNotesAsync(string showKey, string slideId, CancellationToken cancellationToken) => throw new NotSupportedException();

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}
