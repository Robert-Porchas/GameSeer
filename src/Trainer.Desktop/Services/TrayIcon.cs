using Forms = System.Windows.Forms;

namespace Trainer.Desktop.Services;

internal sealed class TrayIcon : IDisposable
{
    private readonly Forms.ContextMenuStrip _menu = new();
    private readonly Forms.NotifyIcon _icon;

    public TrayIcon(Action restore, Action disableAll, Action exit)
    {
        _menu.Items.Add("Open GameSeer", null, (_, _) => restore());
        _menu.Items.Add("Disable all cheats", null, (_, _) => disableAll());
        _menu.Items.Add(new Forms.ToolStripSeparator());
        _menu.Items.Add("Exit GameSeer", null, (_, _) => exit());

        _icon = new Forms.NotifyIcon
        {
            Text = "GameSeer",
            Icon = System.Drawing.SystemIcons.Application,
            ContextMenuStrip = _menu,
            Visible = true
        };
        _icon.DoubleClick += (_, _) => restore();
    }

    public void Notify(string message) =>
        _icon.ShowBalloonTip(3000, "GameSeer", message, Forms.ToolTipIcon.Info);

    public void Dispose()
    {
        _icon.Visible = false;
        _icon.Dispose();
        _menu.Dispose();
    }
}
