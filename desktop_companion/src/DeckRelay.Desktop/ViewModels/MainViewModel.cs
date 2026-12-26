using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text.Json;
using DeckRelay.Core.Session;
using DeckRelay.Server;
using DeckRelay.Server.Serialization;

namespace DeckRelay.Desktop.ViewModels;

/// <summary>
/// Operator window state. Free of WPF types so it can be tested anywhere; host events arrive on
/// other threads and are forwarded through <c>post</c>.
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
        TimeProvider? time = null,
        Func<IReadOnlyList<LanAddress>>? discover = null)
    {
        _host = host;
        _post = post;
        _time = time ?? TimeProvider.System;
        _discover = discover ?? LanAddresses.Discover;
        Start = new RelayCommand(StartAsync, () => !IsRunning && SelectedAddress is not null);
        Stop = new RelayCommand(StopAsync, () => IsRunning);
        NewCode = new RelayCommand(() => Run(ShowNewCode), () => IsRunning && !IsPaired);
        Revoke = new RelayCommand(() => Run(_host.Pairing.Revoke), () => IsPaired);
        Rescan = new RelayCommand(() => _host.Coordinator.RescanDeckAsync(CancellationToken.None), () => CanShareNotes);
        RefreshAddresses = new RelayCommand(() => Run(LoadAddresses), () => !IsRunning);
        _host.Coordinator.SnapshotChanged += _ => _post(NotifyAll);
        _host.Pairing.ControllerChanged += () => _post(OnControllerChanged);
        _host.Diagnostic += text => _post(() => AddLog(text));
        LoadAddresses();
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public RelayCommand Start { get; }

    public RelayCommand Stop { get; }

    public RelayCommand NewCode { get; }

    public RelayCommand Revoke { get; }

    public RelayCommand Rescan { get; }

    public RelayCommand RefreshAddresses { get; }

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

    public bool IsPaired => _host.Pairing.Controller is not null;

    public bool CanShareNotes => _host.Coordinator.Snapshot.Status == SessionStatus.Presenting;

    public string Status => StatusText.Describe(_host.Coordinator.Snapshot);

    public string Slide => StatusText.DescribeSlide(_host.Coordinator.Snapshot);

    public string Connection => !IsRunning ? "Connection is off."
        : _host.Pairing.Controller is { } controller ? $"Connected controller: {controller.ClientName}"
        : "Ready to pair.";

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
        : IsRunning && !IsPaired ? "The code has expired. Create a new one." : "";

    public string ManualPairing => LiveOffer is { } offer
        ? $"Address: {offer.BaseUrl}\nFingerprint: {offer.CertSha256}\nCode: {offer.PairingSecret}"
        : "";

    private QrPayload? LiveOffer =>
        _offer is { } offer && IsRunning && !IsPaired && offer.ExpiresAt > _time.GetUtcNow().UtcDateTime ? offer : null;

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

    private void OnControllerChanged()
    {
        _offer = null;
        AddLog(IsPaired ? "Controller paired." : "Controller access ended.");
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

    private void AddLog(string text)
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
        foreach (var command in new[] { Start, Stop, NewCode, Revoke, Rescan, RefreshAddresses })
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
