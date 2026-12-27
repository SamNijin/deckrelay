using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text.Json;
using DeckRelay.Core.Authorization;
using DeckRelay.Core.Session;
using DeckRelay.Desktop.Devices;
using DeckRelay.Server;
using DeckRelay.Server.Serialization;

namespace DeckRelay.Desktop.ViewModels;

/// <summary>
/// Operator window state. Free of WPF types so it can be tested anywhere; host events arrive on
/// other threads and are forwarded through <c>post</c>. <c>confirm</c> asks the operator a question.
/// </summary>
public sealed class MainViewModel : INotifyPropertyChanged
{
    private const int MaxLogEntries = 100;

    private readonly CompanionHost _host;
    private readonly Action<Action> _post;
    private readonly TimeProvider _time;
    private readonly Func<IReadOnlyList<LanAddress>> _discover;
    private QrPayload? _offer;

    public MainViewModel(
        CompanionHost host,
        Action<Action> post,
        Func<string, bool> confirm,
        TimeProvider? time = null,
        Func<IReadOnlyList<LanAddress>>? discover = null)
    {
        _host = host;
        _post = post;
        Devices = new DevicesViewModel(host, confirm, AddLog);
        _time = time ?? TimeProvider.System;
        _discover = discover ?? LanAddresses.Discover;
        Start = new RelayCommand(StartAsync, () => !IsRunning && SelectedAddress is not null);
        Stop = new RelayCommand(StopAsync, () => IsRunning);
        NewCode = new RelayCommand(() => Run(ShowNewCode), () => IsRunning);
        RevokeAll = new RelayCommand(() => Run(RevokeEveryone), () => Clients.Count > 0);
        Rescan = new RelayCommand(() => _host.Coordinator.RescanDeckAsync(CancellationToken.None), () => CanShareNotes);
        RefreshAddresses = new RelayCommand(() => Run(LoadAddresses), () => !IsRunning);
        _host.Coordinator.SnapshotChanged += _ => _post(NotifyAll);
        _host.Coordinator.Access.Changed += () => _post(OnClientsChanged);
        _host.Diagnostic += text => _post(() => AddLog(text));
        LoadAddresses();
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public RelayCommand Start { get; }

    public RelayCommand Stop { get; }

    public RelayCommand NewCode { get; }

    public RelayCommand RevokeAll { get; }

    public RelayCommand Rescan { get; }

    public RelayCommand RefreshAddresses { get; }

    public DevicesViewModel Devices { get; }

    public ObservableCollection<LanAddress> Addresses { get; } = [];

    public ObservableCollection<string> Log { get; } = [];

    public LanAddress? SelectedAddress
    {
        get;
        set
        {
            field = value;
            NotifyAll();
        }
    }

    public string Port { get; set; } = HostOptions.DefaultPort.ToString(CultureInfo.InvariantCulture);

    public string? Error
    {
        get;
        private set
        {
            field = value;
            NotifyAll();
        }
    }

    public bool IsMock => _host.IsSynthetic;

    public bool IsRunning => _host.IsRunning;

    public bool IsStopped => !IsRunning;

    public bool CanShareNotes => _host.Coordinator.Snapshot.Status == SessionStatus.Presenting;

    public string Status => StatusText.Describe(_host.Coordinator.Snapshot);

    public string Slide => StatusText.DescribeSlide(_host.Coordinator.Snapshot);

    public bool IsPresenting => CanShareNotes;

    public string PresentationName => _host.Coordinator.Snapshot.PresentationName ?? "";

    /// <summary>Position among the visible slides, for the progress bar.</summary>
    public int SlideOrder => _host.Coordinator.Snapshot.Current?.Order ?? 0;

    public int SlideCount => _host.Coordinator.Snapshot.Slides.Slides.Count;

    public bool HasError => !string.IsNullOrEmpty(Error);

    public bool HasPairingCode => LiveOffer is not null;

    public bool HasNoDevices => Clients.Count == 0;

    public string Connection => !IsRunning ? "Connection is off."
        : Clients is not { Count: > 0 } clients ? "Ready to pair."
        : clients.FirstOrDefault(client => client.CanControl) is { } presenter ? $"Device {presenter.Number} is the presenter."
        : "No device has control. Give it to one of the devices below.";

    /// <summary>Setting this asks the host; the displayed value always comes from its confirmed state.</summary>
    public bool NotesShared
    {
        get => _host.Coordinator.Snapshot.SpeakerNotesEnabled;
        set => _ = _host.Coordinator.SetNotesSharingAsync(value, CancellationToken.None);
    }

    /// <summary>QR text, or null when no valid code exists.</summary>
    public string? PairingCode => LiveOffer is { } offer ? JsonSerializer.Serialize(offer, Protocol.Json) : null;

    public string PairingHint => LiveOffer is { } offer
        ? $"Scan with the DeckRelay app. Expires in {Math.Ceiling((offer.ExpiresAt - _time.GetUtcNow().UtcDateTime).TotalSeconds):0} s."
        : !IsRunning ? ""
        : Clients.Count == 0 ? "The code has expired. Create a new one."
        : "Create a new code to add another device.";

    public string ManualPairing => LiveOffer is { } offer
        ? $"Address: {offer.BaseUrl}\nFingerprint: {offer.CertSha256}\nCode: {offer.PairingSecret}"
        : "";

    private IReadOnlyList<ClientAccess> Clients => _host.Coordinator.Access.Clients;

    private QrPayload? LiveOffer =>
        _offer is { } offer && IsRunning && offer.ExpiresAt > _time.GetUtcNow().UtcDateTime ? offer : null;

    /// <summary>Called every second to age the pairing code.</summary>
    public void Tick()
    {
        Notify(nameof(PairingHint));
        if (_offer is not null && LiveOffer is null)
        {
            _offer = null;
            NotifyAll();
        }
    }

    /// <summary>Shows an unexpected error without interrupting the session.</summary>
    internal void ReportProblem(string text) => Error = text;

    private async Task StartAsync()
    {
        Error = null;
        if (!int.TryParse(Port, NumberStyles.None, CultureInfo.InvariantCulture, out var port))
        {
            Error = "Enter a port number between 1024 and 65535.";
            return;
        }

        try
        {
            await _host.StartAsync(new HostOptions { Address = SelectedAddress!.Address, Port = port }, CancellationToken.None);
            ShowNewCode();
        }
        catch (HostStartException exception)
        {
            Error = exception.Message;
        }
    }

    private async Task StopAsync()
    {
        await _host.StopAsync();
        _offer = null;
        NotifyAll();
    }

    private void ShowNewCode()
    {
        _offer = _host.CreatePairingPayload();
        NotifyAll();
    }

    private void RevokeEveryone()
    {
        if (Devices.ConfirmRevokeAll())
        {
            _offer = null;
            _host.Pairing.RevokeAll();
        }
    }

    private void OnClientsChanged()
    {
        if (Devices.Refresh())
        {
            // Pairing used the code up.
            _offer = null;
        }

        NotifyAll();
    }

    private void LoadAddresses()
    {
        var previous = SelectedAddress;
        Addresses.Clear();
        foreach (var address in _discover())
        {
            Addresses.Add(address);
        }

        SelectedAddress = Addresses.FirstOrDefault(address => address.Equals(previous)) ?? Addresses.FirstOrDefault();
        Error = Addresses.Count == 0 ? "No private network was found. Join Wi-Fi or start a hotspot." : null;
    }

    internal void AddLog(string text)
    {
        Log.Insert(0, $"{_time.GetLocalNow():HH:mm:ss}  {text}");
        if (Log.Count > MaxLogEntries)
        {
            Log.RemoveAt(MaxLogEntries);
        }
    }

    private void NotifyAll()
    {
        // An empty name tells bindings that every property may have changed.
        Notify("");
        foreach (var command in new[] { Start, Stop, NewCode, RevokeAll, Rescan, RefreshAddresses })
        {
            command.Refresh();
        }
    }

    private void Notify([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

    private static Task Run(Action action)
    {
        action();
        return Task.CompletedTask;
    }
}
