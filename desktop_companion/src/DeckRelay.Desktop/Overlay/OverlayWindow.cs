using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using DeckRelay.Core.Adapters;
using DeckRelay.Core.Annotations;
using DeckRelay.Server;

namespace DeckRelay.Desktop.Overlay;

/// <summary>
/// A transparent window above the projected slide that shows the pointer and drawings. It never takes the
/// focus or a click, and it changes neither the mouse nor the presentation.
/// </summary>
internal sealed partial class OverlayWindow : Window
{
    private const double DotShare = 0.025;

    private readonly CompanionHost _host;
    private readonly Canvas _canvas = new();
    private readonly Canvas _drawings = new();
    private readonly Ellipse _dot = new()
    {
        Fill = new SolidColorBrush(Color.FromArgb(220, 255, 32, 32)),
        Stroke = Brushes.White,
        StrokeThickness = 2,
    };

    private ScreenArea? _placed;
    private SlideDrawings? _drawn;
    private Size _drawnSize;
    private int _updateQueued;

    public OverlayWindow(CompanionHost host)
    {
        _host = host;
        Title = "DeckRelay overlay";
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        ShowInTaskbar = false;
        ShowActivated = false;
        Topmost = true;
        IsHitTestVisible = false;
        _canvas.Children.Add(_drawings);
        _canvas.Children.Add(_dot);
        Content = _canvas;
        SizeChanged += (_, _) => Refresh();
        DpiChanged += (_, _) => _placed = null;
        host.LaserPointer.Changed += QueueRefresh;
        host.Coordinator.SnapshotChanged += _ => QueueRefresh();
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        var handle = new WindowInteropHelper(this).Handle;
        var style = NativeMethods.GetWindowLongPtr(handle, NativeMethods.ExtendedStyle);
        NativeMethods.SetWindowLongPtr(
            handle,
            NativeMethods.ExtendedStyle,
            style | NativeMethods.StyleTransparent | NativeMethods.StyleNoActivate | NativeMethods.StyleToolWindow);
    }

    /// <summary>Moves arrive faster than the screen refreshes, so at most one refresh waits.</summary>
    private void QueueRefresh()
    {
        if (Interlocked.Exchange(ref _updateQueued, 1) == 0)
        {
            Dispatcher.InvokeAsync(
                () =>
                {
                    Volatile.Write(ref _updateQueued, 0);
                    Refresh();
                },
                DispatcherPriority.Render);
        }
    }

    private void Refresh()
    {
        var snapshot = _host.Coordinator.Snapshot;
        var pointer = _host.LaserPointer.Current;

        // Drawings survive a black screen but must not show on it.
        var drawings = snapshot.IsBlackedOut ? null : snapshot.Drawings;
        if (snapshot.SlideArea is not { } area || (pointer is null && drawings is null))
        {
            Hide();
            _placed = null;
            return;
        }

        if (!IsVisible)
        {
            Show();
        }

        if (_placed != area)
        {
            // Screen pixels, because WPF units differ between screens with different scaling.
            _placed = area;
            NativeMethods.SetWindowPos(
                new WindowInteropHelper(this).Handle,
                NativeMethods.Topmost,
                area.X,
                area.Y,
                area.Width,
                area.Height,
                NativeMethods.NoActivate);
        }

        Draw(drawings);
        _dot.Visibility = pointer is null ? Visibility.Collapsed : Visibility.Visible;
        if (pointer is not { } point)
        {
            return;
        }

        var size = _canvas.ActualHeight * DotShare;
        _dot.Width = _dot.Height = size;
        Canvas.SetLeft(_dot, (point.X * _canvas.ActualWidth) - (size / 2));
        Canvas.SetTop(_dot, (point.Y * _canvas.ActualHeight) - (size / 2));
    }

    private void Draw(SlideDrawings? drawings)
    {
        var size = new Size(_canvas.ActualWidth, _canvas.ActualHeight);
        if (ReferenceEquals(drawings, _drawn) && size == _drawnSize)
        {
            return;
        }

        (_drawn, _drawnSize) = (drawings, size);
        _drawings.Children.Clear();
        foreach (var stroke in drawings?.Strokes ?? [])
        {
            // A line needs two points, so a tap is drawn as a line of no length with round ends.
            var points = stroke.Points.Count == 1 ? [stroke.Points[0], stroke.Points[0]] : stroke.Points;
            _drawings.Children.Add(new Polyline
            {
                Points = [.. points.Select(point => new Point(point.X * size.Width, point.Y * size.Height))],
                Stroke = stroke.Color switch
                {
                    StrokeColor.Blue => Brushes.DodgerBlue,
                    StrokeColor.Green => Brushes.LimeGreen,
                    StrokeColor.Yellow => Brushes.Gold,
                    _ => Brushes.Red,
                },
                StrokeThickness = size.Height * (stroke.Width == StrokeWidth.Thick ? 0.012 : 0.005),
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                StrokeLineJoin = PenLineJoin.Round,
            });
        }
    }

    private static class NativeMethods
    {
        public const int ExtendedStyle = -20;
        public const nint StyleTransparent = 0x20;
        public const nint StyleToolWindow = 0x80;
        public const nint StyleNoActivate = 0x08000000;
        public const nint Topmost = -1;
        public const uint NoActivate = 0x0010;

        [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")]
        public static extern nint GetWindowLongPtr(nint window, int index);

        [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")]
        public static extern nint SetWindowLongPtr(nint window, int index, nint value);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool SetWindowPos(nint window, nint after, int x, int y, int width, int height, uint flags);
    }
}
