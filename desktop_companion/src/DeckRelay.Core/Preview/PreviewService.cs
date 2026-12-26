using System.Security.Cryptography;
using DeckRelay.Core.Adapters;
using DeckRelay.Core.Session;

namespace DeckRelay.Core.Preview;

/// <summary>
/// Serves static slide images. Exports run one at a time and outside the coordinator's gate, so
/// image work never holds up navigation.
/// </summary>
public sealed class PreviewService : IDisposable
{
    /// <summary>Longest image edge in pixels.</summary>
    public const int MaxLongEdge = 1280;

    private static readonly TimeSpan ExportTimeout = TimeSpan.FromSeconds(15);

    private readonly SessionCoordinator _coordinator;
    private readonly IPresentationAdapter _adapter;
    private readonly IPreviewStore _store;
    private readonly SemaphoreSlim _exports = new(1, 1);
    private readonly Lock _prefetchLock = new();
    private CancellationTokenSource _prefetch = new();
    private bool _disposed;

    public PreviewService(SessionCoordinator coordinator, IPresentationAdapter adapter, IPreviewStore store)
    {
        _coordinator = coordinator;
        _adapter = adapter;
        _store = store;
        _coordinator.SnapshotChanged += OnSnapshotChanged;
    }

    public async Task<StoredPreview> GetAsync(string sessionId, string slideId, int deckRevision, CancellationToken cancellationToken)
    {
        _coordinator.RequireSlide(sessionId, slideId, deckRevision);
        var key = new PreviewKey(sessionId, deckRevision, slideId);
        if (_store.Find(key) is { } cached)
        {
            return cached;
        }

        await _exports.WaitAsync(cancellationToken);
        try
        {
            // The wait may have been long enough for the image to appear or the deck to change.
            var showKey = _coordinator.RequireSlide(sessionId, slideId, deckRevision);
            if (_store.Find(key) is { } exported)
            {
                return exported;
            }

            if (!_coordinator.Snapshot.Capabilities.Preview)
            {
                throw new DomainException(ErrorCode.PreviewUnavailable, "Previews are not available for this slideshow.");
            }

            var image = await _adapter.ExportPreviewAsync(showKey, slideId, MaxLongEdge, cancellationToken)
                .WaitAsync(ExportTimeout, cancellationToken);
            _coordinator.RequireSlide(sessionId, slideId, deckRevision);
            var etag = $"\"{Convert.ToHexStringLower(SHA256.HashData(image.Content))[..32]}\"";
            var preview = new StoredPreview(image.Content, image.ContentType, etag);
            _store.Add(key, preview);
            return preview;
        }
        catch (Exception exception) when (exception is AdapterException or TimeoutException)
        {
            throw new DomainException(ErrorCode.PreviewUnavailable, "The preview is temporarily unavailable.");
        }
        finally
        {
            _exports.Release();
        }
    }

    public void Dispose()
    {
        _coordinator.SnapshotChanged -= OnSnapshotChanged;
        lock (_prefetchLock)
        {
            _disposed = true;
            _prefetch.Cancel();
        }

        _store.RetainOnly(null, 0);
    }

    private void OnSnapshotChanged(SessionSnapshot snapshot)
    {
        // Leaving the presenting state keeps no images: a resumed show exports again on demand.
        _store.RetainOnly(snapshot.SessionId, snapshot.DeckRevision);

        CancellationToken token;
        lock (_prefetchLock)
        {
            if (_disposed)
            {
                return;
            }

            _prefetch.Cancel();
            _prefetch.Dispose();
            _prefetch = new CancellationTokenSource();
            token = _prefetch.Token;
        }

        if (snapshot.Status == SessionStatus.Presenting && snapshot.Capabilities.Preview)
        {
            _ = Task.Run(() => PrefetchAsync(snapshot, token), CancellationToken.None);
        }
    }

    private async Task PrefetchAsync(SessionSnapshot snapshot, CancellationToken cancellationToken)
    {
        foreach (var slide in new[] { snapshot.Current, snapshot.Next, snapshot.Previous })
        {
            if (slide is null)
            {
                continue;
            }

            try
            {
                await GetAsync(snapshot.SessionId!, slide.SlideId, snapshot.DeckRevision, cancellationToken);
            }
            catch (DomainException)
            {
                // Best effort: the client's own request reports the failure.
            }
            catch (OperationCanceledException)
            {
                return;
            }
        }
    }
}
