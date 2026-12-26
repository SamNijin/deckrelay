namespace DeckRelay.Core.Authorization;

public enum ClientRole
{
    /// <summary>Controls the slideshow. At most one client holds this role.</summary>
    Presenter,

    /// <summary>Follows the slideshow and changes nothing.</summary>
    Viewer,
}

/// <summary>
/// One paired client and what it may do. <paramref name="Number"/> tells devices with the same name
/// apart and is never reused while the companion runs.
/// </summary>
public sealed record ClientAccess(string ClientId, int Number, string Name, ClientRole Role)
{
    /// <summary>Matters only for viewers.</summary>
    public bool NotesGranted { get; init; }

    public bool IsConnected { get; init; }

    /// <summary>A viewer asked for control and the operator has not answered.</summary>
    public bool ControlRequested { get; init; }

    public bool CanControl => Role == ClientRole.Presenter;

    /// <summary>Notes also need the operator to share them for the running session.</summary>
    public bool CanReadNotes => CanControl || NotesGranted;
}
