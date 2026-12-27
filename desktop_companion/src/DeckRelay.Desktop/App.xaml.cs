using System.Windows;
using DeckRelay.Core.Adapters;
using DeckRelay.Core.Preview;
using DeckRelay.Desktop.Overlay;
using DeckRelay.Desktop.Preview;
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
        AppDomain.CurrentDomain.UnhandledException += (_, error) => ErrorReport.TryWrite((Exception)error.ExceptionObject);
        try
        {
            if (SystemParameters.HighContrast)
            {
                Resources.MergedDictionaries[0] = new ResourceDictionary
                {
                    Source = new Uri("pack://application:,,,/Views/HighContrastColors.xaml"),
                };
            }

            _host = new CompanionHost(
                e.Args.Contains("--mock") ? CreateMock() : CreatePowerPoint(e.Args),
                previewOptions: new PreviewOptions { Compact = PhotoCompressor.Compact });
            var viewModel = new MainViewModel(_host, action => Dispatcher.InvokeAsync(action), Confirm);
            MainWindow = new MainWindow(viewModel);
            MainWindow.Show();
            _ = new OverlayWindow(_host);
            _host.Coordinator.ReadFailed += error =>
            {
                ErrorReport.TryWrite(error);
                var cause = error.GetBaseException();
                Dispatcher.InvokeAsync(() => viewModel.AddLog(
                    $"PowerPoint could not be read ({cause.GetType().Name} 0x{cause.HResult:X8}). Details: {ErrorReport.FilePath}"));
            };
            await _host.InitializeAsync(CancellationToken.None);
            DispatcherUnhandledException += (_, error) =>
            {
                // A window error must not end a running presentation session.
                error.Handled = true;
                ErrorReport.TryWrite(error.Exception);
                viewModel.ReportProblem($"Something went wrong in this window. Details: {ErrorReport.FilePath}");
            };
        }
        catch (Exception exception)
        {
            // Without this the process would end with no window and no message.
            var details = ErrorReport.TryWrite(exception) ? $"\n\nDetails were saved to:\n{ErrorReport.FilePath}" : "";
            System.Windows.MessageBox.Show(
                $"DeckRelay could not start ({exception.GetBaseException().GetType().Name}).{details}",
                "DeckRelay",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            Shutdown(1);
        }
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
