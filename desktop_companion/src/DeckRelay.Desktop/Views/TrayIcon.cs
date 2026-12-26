using System.Drawing;
using System.Windows.Forms;

namespace DeckRelay.Desktop.Views;

/// <summary>Brings the minimized window back. Closing the window, not the icon, exits the app.</summary>
internal sealed class TrayIcon : IDisposable
{
    private readonly NotifyIcon _icon;

    public TrayIcon(Action open)
    {
        _icon = new NotifyIcon { Icon = SystemIcons.Application, Text = "DeckRelay", Visible = true };
        _icon.DoubleClick += (_, _) => open();
        _icon.ContextMenuStrip = new ContextMenuStrip();
        _icon.ContextMenuStrip.Items.Add("Open DeckRelay", null, (_, _) => open());
    }

    public void Dispose()
    {
        _icon.Visible = false;
        _icon.ContextMenuStrip?.Dispose();
        _icon.Dispose();
    }
}
