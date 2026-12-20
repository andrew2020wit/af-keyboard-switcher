using System.Windows.Forms;

namespace AfKeyboardSwitcher.UI;

/// <summary>The icon in the notification area with the menu of the application.</summary>
internal sealed class TrayIcon : IDisposable
{
    private readonly ContextMenuStrip _menu = new();
    private readonly NotifyIcon _icon;

    public TrayIcon(Action showSettings, Action<bool> setEnabled, Action exit)
    {
        var enabledItem = new ToolStripMenuItem("Enabled") { Checked = true, CheckOnClick = true };
        enabledItem.CheckedChanged += (_, _) => setEnabled(enabledItem.Checked);

        _menu.Items.Add("Settings...", null, (_, _) => showSettings());
        _menu.Items.Add(enabledItem);
        _menu.Items.Add(new ToolStripSeparator());
        _menu.Items.Add("Exit", null, (_, _) => exit());

        using var iconFile = System.Windows.Application.GetResourceStream(
            new Uri("pack://application:,,,/Assets/app.ico")).Stream;

        _icon = new NotifyIcon
        {
            Icon = new System.Drawing.Icon(iconFile, SystemInformation.SmallIconSize),
            Text = "AF Keyboard Switcher: Ctrl+C+C",
            ContextMenuStrip = _menu,
            Visible = true,
        };
        _icon.DoubleClick += (_, _) => showSettings();
    }

    public void Dispose()
    {
        // A hidden icon disappears at once, otherwise it stays until the mouse passes over it.
        _icon.Visible = false;
        _icon.Dispose();
        _menu.Dispose();
    }
}
