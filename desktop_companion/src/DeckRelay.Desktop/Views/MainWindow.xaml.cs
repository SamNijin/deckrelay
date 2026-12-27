using System.ComponentModel;
using System.Windows;
using System.Windows.Threading;
using DeckRelay.Desktop.ViewModels;

namespace DeckRelay.Desktop.Views;

public partial class MainWindow : Window
{
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(1) };
    private readonly TrayIcon _tray;

    public MainWindow(MainViewModel viewModel)
    {
        InitializeComponent();

        // Keep the whole window on a small or strongly scaled screen.
        Width = Math.Min(Width, SystemParameters.WorkArea.Width);
        Height = Math.Min(Height, SystemParameters.WorkArea.Height);
        DataContext = viewModel;
        _timer.Tick += (_, _) => viewModel.Tick();
        _timer.Start();
        _tray = new TrayIcon(Restore);
    }

    protected override void OnStateChanged(EventArgs e)
    {
        base.OnStateChanged(e);
        if (WindowState == WindowState.Minimized)
        {
            Hide();
        }
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        base.OnClosing(e);
        _timer.Stop();
        _tray.Dispose();
    }

    private void Restore()
    {
        Show();
        WindowState = WindowState.Normal;
        Activate();
    }
}
