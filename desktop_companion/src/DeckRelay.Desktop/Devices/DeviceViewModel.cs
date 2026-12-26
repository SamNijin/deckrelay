using System.ComponentModel;
using DeckRelay.Core.Authorization;
using DeckRelay.Desktop.ViewModels;

namespace DeckRelay.Desktop.Devices;

/// <summary>One paired device. Shows only rights confirmed by the register.</summary>
public sealed class DeviceViewModel : INotifyPropertyChanged
{
    private readonly DevicesViewModel _owner;
    private ClientAccess _access;

    internal DeviceViewModel(DevicesViewModel owner, ClientAccess access)
    {
        _owner = owner;
        _access = access;
        GiveControl = new RelayCommand(() => _owner.GiveControlAsync(_access), () => IsViewer);
        Dismiss = new RelayCommand(() => Run(() => _owner.Dismiss(_access)), () => AsksForControl);
        Revoke = new RelayCommand(() => Run(() => _owner.Revoke(_access)));
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public RelayCommand GiveControl { get; }

    public RelayCommand Dismiss { get; }

    public RelayCommand Revoke { get; }

    public string Title => $"Device {_access.Number}: {_access.Name}";

    public string Status => string.Join(", ", new[]
    {
        IsViewer ? "Viewer" : "Presenter",
        _access.IsConnected ? "connected" : "not connected",
        AsksForControl ? "asks for control" : "",
    }.Where(text => text.Length > 0));

    public bool IsViewer => !_access.CanControl;

    public bool AsksForControl => _access.ControlRequested;

    /// <summary>Setting this asks the register; the displayed value always comes from it.</summary>
    public bool NotesAllowed
    {
        get => _access.NotesGranted;
        set => _owner.AllowNotes(_access, value);
    }

    internal string ClientId => _access.ClientId;

    internal void Update(ClientAccess access)
    {
        if (access == _access)
        {
            return;
        }

        _access = access;

        // An empty name tells bindings that every property may have changed.
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(""));
        GiveControl.Refresh();
        Dismiss.Refresh();
    }

    private static Task Run(Action action)
    {
        action();
        return Task.CompletedTask;
    }
}
