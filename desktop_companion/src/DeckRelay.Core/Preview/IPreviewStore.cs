namespace DeckRelay.Core.Preview;

/// <summary>Identifies one image. A new deck revision never reuses an older image.</summary>
public sealed record PreviewKey(string SessionId, int DeckRevision, string SlideId);

public sealed record StoredPreview(byte[] Content, string ContentType, string ETag);

/// <summary>Bounded, thread-safe image storage.</summary>
public interface IPreviewStore
{
    StoredPreview? Find(PreviewKey key);

    void Add(PreviewKey key, StoredPreview preview);

    /// <summary>Evicts everything outside the given deck revision; a null session evicts all.</summary>
    void RetainOnly(string? sessionId, int deckRevision);
}
