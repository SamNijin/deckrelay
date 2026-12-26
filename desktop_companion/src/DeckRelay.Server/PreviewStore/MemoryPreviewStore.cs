using DeckRelay.Core.Preview;

namespace DeckRelay.Server.PreviewStore;

/// <summary>Least-recently-used image cache with a byte limit. Slide images never reach the disk here.</summary>
public sealed class MemoryPreviewStore(long maxBytes = MemoryPreviewStore.DefaultMaxBytes) : IPreviewStore
{
    public const long DefaultMaxBytes = 64 * 1024 * 1024;

    private readonly Lock _lock = new();
    private readonly LinkedList<(PreviewKey Key, StoredPreview Preview)> _items = new();
    private readonly Dictionary<PreviewKey, LinkedListNode<(PreviewKey Key, StoredPreview Preview)>> _index = [];
    private long _bytes;

    public int Count
    {
        get
        {
            lock (_lock)
            {
                return _index.Count;
            }
        }
    }

    public StoredPreview? Find(PreviewKey key)
    {
        lock (_lock)
        {
            if (!_index.TryGetValue(key, out var node))
            {
                return null;
            }

            _items.Remove(node);
            _items.AddFirst(node);
            return node.Value.Preview;
        }
    }

    public void Add(PreviewKey key, StoredPreview preview)
    {
        lock (_lock)
        {
            Remove(key);
            _index[key] = _items.AddFirst((key, preview));
            _bytes += preview.Content.Length;
            while (_bytes > maxBytes && _items.Last is { } oldest)
            {
                Remove(oldest.Value.Key);
            }
        }
    }

    public void RetainOnly(string? sessionId, int deckRevision)
    {
        lock (_lock)
        {
            foreach (var key in _index.Keys.Where(key => key.SessionId != sessionId || key.DeckRevision != deckRevision).ToArray())
            {
                Remove(key);
            }
        }
    }

    private void Remove(PreviewKey key)
    {
        if (_index.Remove(key, out var node))
        {
            _items.Remove(node);
            _bytes -= node.Value.Preview.Content.Length;
        }
    }
}
