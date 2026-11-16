using System;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;

namespace PranKey;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        SynchronizationContext.SetSynchronizationContext(new WindowsFormsSynchronizationContext());
        Application.Run(new PrankApplicationContext());
    }
}

internal sealed class PrankApplicationContext : ApplicationContext
{
    private readonly KeyboardPrankService _prankService;
    private readonly NotifyIcon _trayIcon;
    private readonly ToolStripMenuItem _toggleItem;

    public PrankApplicationContext()
    {
        _prankService = new KeyboardPrankService(minKeys: 20, maxKeys: 50);

        var trayMenu = new ContextMenuStrip();
        _toggleItem = new ToolStripMenuItem("Pause", null, (_, _) => ToggleService());
        var exitItem = new ToolStripMenuItem("Exit", null, (_, _) => ExitThread());
        trayMenu.Items.AddRange(new ToolStripItem[] { _toggleItem, new ToolStripSeparator(), exitItem });

        _trayIcon = new NotifyIcon
        {
            Text = "PranKey",
            Icon = SystemIcons.Application,
            ContextMenuStrip = trayMenu,
            Visible = true
        };

        _prankService.StateChanged += (_, _) => UpdateTray();
        _prankService.Start();
        UpdateTray();
    }

    private void ToggleService()
    {
        if (_prankService.IsRunning) _prankService.Stop();
        else _prankService.Start();
    }

    private void UpdateTray()
    {
        bool running = _prankService.IsRunning;
        _toggleItem.Text = running ? "Pause" : "Start";
        _trayIcon.Text = running
            ? $"PranKey ({_prankService.KeysTyped}/{_prankService.NextThreshold})"
            : "PranKey (Paused)";
    }

    protected override void ExitThreadCore()
    {
        _prankService.Dispose();
        _trayIcon.Visible = false;
        _trayIcon.Dispose();
        base.ExitThreadCore();
    }
}