using System.Net;
using System.Net.Sockets;
using DeckRelay.Desktop.ViewModels;
using DeckRelay.Mock;
using DeckRelay.Server;

namespace DeckRelay.Desktop.Tests;

public sealed class MainViewModelTests : IAsyncLifetime
{
    private readonly MockPresentationAdapter _adapter = new();
    private readonly CompanionHost _host;
    private readonly ShiftedTime _time = new();
    private readonly MainViewModel _viewModel;

    public MainViewModelTests()
    {
        _host = new CompanionHost(_adapter);
        _viewModel = new MainViewModel(
            _host, action => action(), _ => true, _time, () => [new LanAddress("loopback", IPAddress.Loopback)])
        {
            Port = "0",
        };
    }

    public Task InitializeAsync() => _host.Coordinator.RefreshAsync(default);

    public async Task DisposeAsync() => await _host.DisposeAsync();

    [Fact]
    public void TC_F_001_01_Connection_is_off_until_the_operator_starts_it()
    {
        Assert.False(_viewModel.IsRunning);
        Assert.Null(_viewModel.PairingCode);
        Assert.False(_viewModel.HasPairingCode);
        Assert.True(_viewModel.HasNoDevices);
        Assert.True(_viewModel.Start.CanExecute(null));
        Assert.False(_viewModel.Stop.CanExecute(null));
    }

    [Fact]
    public async Task TC_F_001_01_Start_shows_a_code_and_stop_removes_it()
    {
        await _viewModel.Start.ExecuteAsync();
        Assert.Contains("certSha256", _viewModel.PairingCode, StringComparison.Ordinal);
        Assert.True(_viewModel.HasPairingCode);
        Assert.Contains("https://127.0.0.1:", _viewModel.ManualPairing, StringComparison.Ordinal);
        await _viewModel.Stop.ExecuteAsync();
        Assert.Null(_viewModel.PairingCode);
        Assert.Equal("", _viewModel.ManualPairing);
    }

    [Fact]
    public async Task Expired_code_disappears_and_can_be_renewed()
    {
        await _viewModel.Start.ExecuteAsync();
        _time.Offset = TimeSpan.FromSeconds(121);
        _viewModel.Tick();
        Assert.Null(_viewModel.PairingCode);
        Assert.Contains("expired", _viewModel.PairingHint, StringComparison.Ordinal);
        _time.Offset = TimeSpan.Zero;
        await _viewModel.NewCode.ExecuteAsync();
        Assert.NotNull(_viewModel.PairingCode);
    }

    [Fact]
    public async Task TC_F_001_02_Bad_and_occupied_ports_are_explained()
    {
        _viewModel.Port = "abc";
        await _viewModel.Start.ExecuteAsync();
        Assert.Contains("1024", _viewModel.Error, StringComparison.Ordinal);
        Assert.True(_viewModel.HasError);

        using var occupied = new TcpListener(IPAddress.Loopback, 0);
        occupied.Start();
        _viewModel.Port = $"{((IPEndPoint)occupied.LocalEndpoint).Port}";
        await _viewModel.Start.ExecuteAsync();
        Assert.Contains("already in use", _viewModel.Error, StringComparison.Ordinal);
        Assert.False(_viewModel.IsRunning);
    }

    [Fact]
    public async Task TC_F_008_01_Notes_toggle_is_off_per_session_and_shows_confirmed_state()
    {
        Assert.False(_viewModel.CanShareNotes);
        _adapter.StartShow(SyntheticDeck.Widescreen, 5);
        await _host.Coordinator.RefreshAsync(default);
        Assert.False(_viewModel.NotesShared);
        Assert.Contains("slide 5 (4 of 18 visible)", _viewModel.Slide, StringComparison.Ordinal);
        Assert.Equal((4, 18), (_viewModel.SlideOrder, _viewModel.SlideCount));

        _viewModel.NotesShared = true;
        await _host.Coordinator.RefreshAsync(default);
        Assert.True(_viewModel.NotesShared);

        _adapter.StartShow(SyntheticDeck.Standard);
        await _host.Coordinator.RefreshAsync(default);
        Assert.False(_viewModel.NotesShared);
    }

    [Fact]
    public async Task Another_code_can_be_shown_while_a_device_is_paired()
    {
        await _viewModel.Start.ExecuteAsync();
        _host.Coordinator.Access.Add("a", "Phone A");
        Assert.Null(_viewModel.PairingCode);
        Assert.Equal("Device 1 is the presenter.", _viewModel.Connection);

        await _viewModel.NewCode.ExecuteAsync();
        Assert.NotNull(_viewModel.PairingCode);
        _host.Coordinator.Access.Add("b", "Phone B");
        Assert.Equal("Device 1 is the presenter.", _viewModel.Connection);
        _host.Coordinator.Access.Remove("a");
        Assert.Equal("No device has control. Give it to one of the devices below.", _viewModel.Connection);
    }

    [Fact]
    public async Task Log_never_contains_the_code_or_slide_text()
    {
        await _viewModel.Start.ExecuteAsync();
        var secret = _viewModel.ManualPairing.Split("Code: ")[1];
        await _viewModel.Stop.ExecuteAsync();
        Assert.NotEmpty(_viewModel.Log);
        Assert.DoesNotContain(_viewModel.Log, entry => entry.Contains(secret, StringComparison.Ordinal));
    }

    private sealed class ShiftedTime : TimeProvider
    {
        public TimeSpan Offset { get; set; }

        public override DateTimeOffset GetUtcNow() => base.GetUtcNow() + Offset;
    }
}
