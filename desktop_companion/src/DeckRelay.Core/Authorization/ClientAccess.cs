namespace DeckRelay.Core.Authorization;

public enum ClientRole
{
    /// <summary>Controls the slideshow. At most one client holds this role.</summary>
    Presenter,

    /// <summary>Follows the slideshow and changes nothing.</summary>
    Viewer,
}

/// <summary>What one paired client may do. <paramref name="NotesGranted"/> matters only for viewers.</summary>
public sealed record ClientAccess(string ClientId, string Name, ClientRole Role, bool NotesGranted)
{
    public bool CanControl => Role == ClientRole.Presenter;

    /// <summary>Notes also need the operator to share them for the running session.</summary>
    public bool CanReadNotes => CanControl || NotesGranted;
}
