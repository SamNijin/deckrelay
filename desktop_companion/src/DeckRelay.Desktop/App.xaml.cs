using System.Windows;
using DeckRelay.Core.Adapters;
using DeckRelay.Desktop.Overlay;
using DeckRelay.Desktop.ViewModels;
using DeckRelay.Desktop.Views;
using DeckRelay.Mock;
using DeckRelay.PowerPoint;
using DeckRelay.Server;

namespace DeckRelay.Desktop;

/// <summary>Composition root: chooses the adapter and owns the host for the life of the window.</summary>
public partial class App : System.Windows.Application
{
    private CompanionHost? _host;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        _host = new CompanionHost(e.Args.Contains("--mock") ? CreateMock() : CreatePowerPoint(e.Args));
        var viewModel = new MainViewModel(_host, action => Dispatcher.InvokeAsync(action), Confirm);
        MainWindow = new MainWindow(viewModel);
        MainWindow.Show();
        _ = new OverlayWindow(_host);
        await _host.InitializeAsync(CancellationToken.None);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        // Runs off the UI thread because host callbacks post back to the dispatcher.
        if (_host is { } host)
        {
            Task.Run(async () => await host.DisposeAsync()).Wait(TimeSpan.FromSeconds(10));
        }

        base.OnExit(e);
    }

    private static bool Confirm(string question) => System.Windows.MessageBox.Show(
        question, "DeckRelay", MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) == MessageBoxResult.Yes;

    /// <summary>Pointer and drawing need a switch until they have been verified with a real slideshow.</summary>
    private static PowerPointAdapter CreatePowerPoint(string[] arguments) =>
        new(laserPointer: arguments.Contains("--pointer"), drawing: arguments.Contains("--drawing"));

    private static MockPresentationAdapter CreateMock()
    {
        var adapter = new MockPresentationAdapter();
        adapter.StartShow(SyntheticDeck.Widescreen);
        return adapter;
    }
}
