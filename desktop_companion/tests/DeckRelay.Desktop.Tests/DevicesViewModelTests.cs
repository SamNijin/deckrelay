using DeckRelay.Core.Authorization;
using DeckRelay.Desktop.Devices;
using DeckRelay.Desktop.ViewModels;
using DeckRelay.Mock;
using DeckRelay.Server;

namespace DeckRelay.Desktop.Tests;

public sealed class DevicesViewModelTests : IAsyncLifetime
{
    private readonly CompanionHost _host = new(new MockPresentationAdapter());
    private readonly List<string> _questions = [];
    private readonly MainViewModel _viewModel;
    private bool _answer = true;

    public DevicesViewModelTests()
    {
        _viewModel = new MainViewModel(
            _host,
            action => action(),
            question =>
            {
                _questions.Add(question);
                return _answer;
            },
            discover: () => []);
        Access.Add("a", "Android phone");
        Access.Add("b", "Android phone");
    }

    private AccessRegister Access => _host.Coordinator.Access;

    private DeviceViewModel First => _viewModel.Devices.Items[0];

    private DeviceViewModel Second => _viewModel.Devices.Items[1];

    public Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync() => await _host.DisposeAsync();

    [Fact]
    public void Devices_with_the_same_name_can_be_told_apart()
    {
        Assert.Equal(("Device 1: Android phone", "Presenter, not connected"), (First.Title, First.Status));
        Assert.Equal(("Device 2: Android phone", "Viewer, not connected"), (Second.Title, Second.Status));
        Access.Remove("b");
        Access.Add("c", "Android phone");
        Assert.Equal("Device 3: Android phone", Second.Title);
    }

    [Fact]
    public async Task TC_F_018_01_Control_moves_only_after_confirmation()
    {
        Access.RequestControl("b");
        Assert.Equal("Viewer, not connected, asks for control", Second.Status);
        Assert.False(First.GiveControl.CanExecute(null));

        _answer = false;
        await Second.GiveControl.ExecuteAsync();
        Assert.True(Second.IsViewer);
        _answer = true;
        await Second.GiveControl.ExecuteAsync();

        Assert.Equal((true, false, false), (First.IsViewer, Second.IsViewer, Second.AsksForControl));
        Assert.All(_questions, question => Assert.Equal("Give control to device 2? Device 1 can then only watch.", question));
        Assert.Equal(
            ["Device 2 is now the presenter.", "Device 1 is now a viewer.", "Device 2 asks for control."],
            _viewModel.Log.Take(3).Select(entry => entry[10..]));
    }

    [Fact]
    public async Task TC_F_018_01_A_device_revoked_during_the_question_gets_nothing()
    {
        var gone = Second;
        Access.Remove("b");
        await gone.GiveControl.ExecuteAsync();
        Assert.False(First.IsViewer);
        Assert.EndsWith("Device 2 is no longer paired. Control did not change.", _viewModel.Log[0], StringComparison.Ordinal);
    }

    [Fact]
    public async Task TC_F_018_01_Notes_permission_and_dismissal_come_from_the_register()
    {
        Second.NotesAllowed = true;
        Assert.True(Access.Find("b")!.CanReadNotes);
        Assert.True(Second.NotesAllowed);
        Access.RequestControl("b");
        await Second.Dismiss.ExecuteAsync();
        Assert.False(Second.AsksForControl);
        Assert.True(Second.IsViewer);
    }

    [Fact]
    public void TC_F_018_01_Activity_has_numbers_but_no_names()
    {
        Assert.Equal(2, _viewModel.Log.Count);
        Assert.DoesNotContain(_viewModel.Log, entry => entry.Contains("Android", StringComparison.Ordinal));
    }
}
