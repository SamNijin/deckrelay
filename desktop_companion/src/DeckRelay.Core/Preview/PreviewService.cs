using System.Diagnostics.CodeAnalysis;
using System.Security.Cryptography;
using DeckRelay.Core.Adapters;
using DeckRelay.Core.Navigation;
using DeckRelay.Core.Session;

namespace DeckRelay.Core.Preview;

/// <summary>
/// Serves static slide images. One worker exports one image at a time, outside the coordinator's gate,
/// so image work never holds up navigation. It takes the most useful image next: what a client asked
/// for, then the slides around the current one, then the rest of the deck while nothing else happens.
/// </summary>
public sealed class PreviewService : IDisposable
{
    /// <summary>Longest image edge in pixels.</summary>
    public const int MaxLongEdge = 1280;

    private readonly SessionCoordinator _coordinator;
    private readonly IPresentationAdapter _adapter;
    private readonly IPreviewStore _store;
    private readonly PreviewOptions _options;
    private readonly TimeProvider _time;
    private readonly CancellationTokenSource _stopping = new();
    private readonly SemaphoreSlim _wake = new(0, 1);

    // Everything below is guarded by the lock.
    private readonly Lock _lock = new();
    private readonly List<Export> _requests = [];
    private readonly HashSet<string> _triedNearby = [];
    private readonly HashSet<string> _triedDeck = [];
    private Export? _running;
    private SessionSnapshot _snapshot;
    private PreviewStatistics _statistics = new();
    private long _slideChangedAt;
    private long _lastDeckExportAt;
    private TimeSpan _pause;
    private bool _reported;
    private bool _disposed;

    public PreviewService(
        SessionCoordinator coordinator, IPresentationAdapter adapter, IPreviewStore store, PreviewOptions? options = null, TimeProvider? time = null)
    {
        _coordinator = coordinator;
        _adapter = adapter;
        _store = store;
        _options = options ?? new PreviewOptions();
        _time = time ?? TimeProvider.System;
        _snapshot = coordinator.Snapshot;
        _coordinator.SnapshotChanged += OnSnapshotChanged;
        _coordinator.Access.Changed += Wake;
        _ = Task.Run(RunAsync);
    }

    /// <summary>Raised once per deck revision when all planned images are ready. Contains only numbers.</summary>
    public event Action<PreviewStatistics>? DeckReady;

    public async Task<StoredPreview> GetAsync(string sessionId, string slideId, int deckRevision, CancellationToken cancellationToken)
    {
        _coordinator.RequireSlide(sessionId, slideId, deckRevision);
        var key = new PreviewKey(sessionId, deckRevision, slideId);
        Export export;
        lock (_lock)
        {
            if (_store.Find(key) is { } stored)
            {
                return stored;
            }

            if (_disposed)
            {
                throw Unavailable();
            }

            if (_running?.Key == key)
            {
                export = _running;
            }
            else if (_requests.Find(request => request.Key == key) is { } waiting)
            {
                export = waiting;
            }
            else
            {
                export = new Export(key);
                _requests.Add(export);
            }
        }

        Wake();

        // A client that stops waiting does not stop the export: the image is kept for the next request.
        return await export.Result.Task.WaitAsync(cancellationToken);
    }

    public void Dispose()
    {
        _coordinator.SnapshotChanged -= OnSnapshotChanged;
        _coordinator.Access.Changed -= Wake;
        lock (_lock)
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            foreach (var request in _requests)
            {
                request.Fail(Unavailable());
            }

            _requests.Clear();
        }

        _stopping.Cancel();
        _store.RetainOnly(null, 0);
    }

    private static DomainException Unavailable() =>
        new(ErrorCode.PreviewUnavailable, "The preview is temporarily unavailable.");

    private void OnSnapshotChanged(SessionSnapshot snapshot)
    {
        lock (_lock)
        {
            // Leaving the presenting state keeps no images: a resumed show exports again on demand.
            _store.RetainOnly(snapshot.SessionId, snapshot.DeckRevision);
            if (snapshot.SessionId != _snapshot.SessionId || snapshot.DeckRevision != _snapshot.DeckRevision)
            {
                _triedDeck.Clear();
                _triedNearby.Clear();
                _statistics = new PreviewStatistics();
                _reported = false;
            }

            if (snapshot.Current != _snapshot.Current)
            {
                _triedNearby.Clear();
                _slideChangedAt = _time.GetTimestamp();
            }

            _snapshot = snapshot;
        }

        Wake();
    }

    private void Wake()
    {
        lock (_lock)
        {
            if (_wake.CurrentCount == 0)
            {
                _wake.Release();
            }
        }
    }

    private async Task RunAsync()
    {
        try
        {
            while (true)
            {
                if (TakeNext(out var export, out var wait))
                {
                    await RunAsync(export);
                }
                else
                {
                    await _wake.WaitAsync(wait, _stopping.Token);
                }

                _stopping.Token.ThrowIfCancellationRequested();
            }
        }
        catch (OperationCanceledException)
        {
            // Stopping.
        }
    }

    private bool TakeNext([NotNullWhen(true)] out Export? export, out TimeSpan wait)
    {
        PreviewStatistics? ready = null;
        lock (_lock)
        {
            wait = Timeout.InfiniteTimeSpan;
            export = TakeRequest() ?? TakeNearby() ?? TakeFromDeck(ref wait, ref ready);
            _running = export;
        }

        if (ready is not null)
        {
            DeckReady?.Invoke(ready);
        }

        return export is not null;
    }

    private Export? TakeRequest()
    {
        if (_requests.Count == 0)
        {
            return null;
        }

        var index = Math.Max(0, _requests.FindIndex(request => request.Key.SlideId == _snapshot.Current?.SlideId));
        var request = _requests[index];
        _requests.RemoveAt(index);
        return request;
    }

    private Export? TakeNearby() => CanPrepare
        ? Take(PreviewPlan.Nearby(_snapshot.Slides.Slides, _snapshot.Current!, _options.SlidesAhead), _triedNearby)
        : null;

    private Export? TakeFromDeck(ref TimeSpan wait, ref PreviewStatistics? ready)
    {
        // Without a listening device nobody needs the images, so PowerPoint is left alone.
        if (!CanPrepare || _reported || !_coordinator.Access.Clients.Any(client => client.IsConnected))
        {
            return null;
        }

        var quiet = _options.QuietTime - _time.GetElapsedTime(_slideChangedAt);
        var pause = _lastDeckExportAt == 0 ? TimeSpan.Zero : _pause - _time.GetElapsedTime(_lastDeckExportAt);
        var remaining = quiet > pause ? quiet : pause;
        if (remaining > TimeSpan.Zero)
        {
            wait = remaining + TimeSpan.FromMilliseconds(1);
            return null;
        }

        var export = _statistics.TotalBytes < _options.DeckBudgetBytes
            ? Take(PreviewPlan.Deck(_snapshot.Slides.Slides, _snapshot.Current!), _triedDeck)
            : null;
        if (export is null)
        {
            _reported = true;
            ready = _statistics;
            return null;
        }

        export.IsForDeck = true;
        return export;
    }

    private bool CanPrepare =>
        _snapshot is { Status: SessionStatus.Presenting, Capabilities.Preview: true, Current: not null, SessionId: not null };

    /// <summary>Each slide is tried once, so a slide that fails cannot keep PowerPoint busy.</summary>
    private Export? Take(IEnumerable<EligibleSlide> slides, HashSet<string> tried)
    {
        foreach (var slide in slides)
        {
            var key = new PreviewKey(_snapshot.SessionId!, _snapshot.DeckRevision, slide.SlideId);
            if (tried.Add(slide.SlideId) && _store.Find(key) is null)
            {
                return new Export(key);
            }
        }

        return null;
    }

    private async Task RunAsync(Export export)
    {
        try
        {
            var preview = await ExportAsync(export);
            lock (_lock)
            {
                _running = null;
                if (!_disposed && _snapshot.SessionId == export.Key.SessionId && _snapshot.DeckRevision == export.Key.DeckRevision)
                {
                    _store.Add(export.Key, preview);
                }
            }

            export.Result.TrySetResult(preview);
        }
        catch (Exception exception)
        {
            lock (_lock)
            {
                _running = null;
            }

            export.Fail(exception as DomainException ?? Unavailable());
        }
    }

    private async Task<StoredPreview> ExportAsync(Export export)
    {
        var (sessionId, deckRevision, slideId) = export.Key;
        var showKey = _coordinator.RequireSlide(sessionId, slideId, deckRevision);
        if (!_coordinator.Snapshot.Capabilities.Preview)
        {
            throw new DomainException(ErrorCode.PreviewUnavailable, "Previews are not available for this slideshow.");
        }

        using var limit = CancellationTokenSource.CreateLinkedTokenSource(_stopping.Token);
        var started = _time.GetTimestamp();
        PreviewImage image;
        try
        {
            image = await _adapter.ExportPreviewAsync(showKey, slideId, MaxLongEdge, limit.Token)
                .WaitAsync(_options.ExportTimeout, _time, _stopping.Token);
        }
        finally
        {
            // An export that still waits for PowerPoint after the timeout must not start later.
            await limit.CancelAsync();
            if (export.IsForDeck)
            {
                lock (_lock)
                {
                    // PowerPoint rests at least as long as it worked.
                    var duration = _time.GetElapsedTime(started);
                    _lastDeckExportAt = _time.GetTimestamp();
                    _pause = duration > _options.MinimumPause ? duration : _options.MinimumPause;
                }
            }
        }

        var elapsed = _time.GetElapsedTime(started);
        image = _options.Compact(image);
        _coordinator.RequireSlide(sessionId, slideId, deckRevision);
        lock (_lock)
        {
            _statistics = _statistics.With(elapsed, image.Content.Length);
        }

        var etag = $"\"{Convert.ToHexStringLower(SHA256.HashData(image.Content))[..32]}\"";
        return new StoredPreview(image.Content, image.ContentType, etag);
    }

    private sealed class Export(PreviewKey key)
    {
        public PreviewKey Key { get; } = key;

        public bool IsForDeck { get; set; }

        public TaskCompletionSource<StoredPreview> Result { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public void Fail(Exception exception)
        {
            Result.TrySetException(exception);

            // Images prepared in advance have no waiting client to observe the error.
            _ = Result.Task.Exception;
        }
    }
}
