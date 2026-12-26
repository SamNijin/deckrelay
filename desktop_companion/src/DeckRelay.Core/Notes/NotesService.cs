using DeckRelay.Core.Adapters;
using DeckRelay.Core.Session;

namespace DeckRelay.Core.Notes;

public enum NotesStatus
{
    Available,
    Disabled,
    NotSupported,
    Unavailable,
}

/// <summary><paramref name="Text"/> is non-null only when notes are available; empty means no notes.</summary>
public sealed record NotesResult(NotesStatus Status, string? Text);

/// <summary>Reads speaker notes only while the operator shares them. Never stores or logs text.</summary>
public sealed class NotesService(SessionCoordinator coordinator, IPresentationAdapter adapter)
{
    private static readonly TimeSpan ReadTimeout = TimeSpan.FromSeconds(5);

    public async Task<NotesResult> GetAsync(string sessionId, string slideId, int deckRevision, CancellationToken cancellationToken)
    {
        var showKey = coordinator.RequireSlide(sessionId, slideId, deckRevision);
        if (Denied() is { } denied)
        {
            return denied;
        }

        string text;
        try
        {
            text = await adapter.GetNotesAsync(showKey, slideId, cancellationToken).WaitAsync(ReadTimeout, cancellationToken);
        }
        catch (Exception exception) when (exception is AdapterException or TimeoutException)
        {
            return new NotesResult(NotesStatus.Unavailable, null);
        }

        // Sharing, the session or the deck may have changed while the engine was reading.
        coordinator.RequireSlide(sessionId, slideId, deckRevision);
        return Denied() ?? new NotesResult(NotesStatus.Available, text);
    }

    private NotesResult? Denied()
    {
        var snapshot = coordinator.Snapshot;
        if (!snapshot.Capabilities.SpeakerNotes)
        {
            return new NotesResult(NotesStatus.NotSupported, null);
        }

        return snapshot.SpeakerNotesEnabled ? null : new NotesResult(NotesStatus.Disabled, null);
    }
}
