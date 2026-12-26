using System;
using System.Drawing;
using System.IO;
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
    private readonly Icon _appIcon;
    private readonly Icon _trayAppIcon;
    private readonly NotifyIcon _trayIcon;
    private readonly ToolStripMenuItem _toggleItem;
    private MainForm? _mainForm;

    public PrankApplicationContext()
    {
        AppSettings settings = SettingsStore.Load();
        _prankService = new KeyboardPrankService(settings.MinKeys, settings.MaxKeys)
        {
            EnableRepeat = settings.EnableRepeat,
            EnableDrop = settings.EnableDrop,
            EnableNearby = settings.EnableNearby
        };
        _appIcon = LoadEmbeddedIcon();
        _trayAppIcon = new Icon(_appIcon, SystemInformation.SmallIconSize);

        var trayMenu = new ContextMenuStrip();
        var showItem = new ToolStripMenuItem("Show Controls", null, (_, _) => ShowControls());
        _toggleItem = new ToolStripMenuItem("Pause", null, (_, _) => ToggleService());
        var exitItem = new ToolStripMenuItem("Exit", null, (_, _) => ExitThread());
        trayMenu.Items.AddRange(new ToolStripItem[] { showItem, _toggleItem, new ToolStripSeparator(), exitItem });

        _trayIcon = new NotifyIcon
        {
            Text = "PranKey",
            Icon = _trayAppIcon,
            ContextMenuStrip = trayMenu,
            Visible = true
        };
        _trayIcon.DoubleClick += (_, _) => ShowControls();

        _prankService.StateChanged += (_, _) => UpdateTray();

        try
        {
            _prankService.Start();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Could not start keyboard hook: {ex.Message}",
                "PranKey",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }

        UpdateTray();
    }

    private static Icon LoadEmbeddedIcon()
    {
        using Stream? stream = typeof(PrankApplicationContext).Assembly.GetManifestResourceStream("PranKey.icon.ico");
        if (stream != null)
        {
            return new Icon(stream);
        }

        return (Icon)SystemIcons.Application.Clone();
    }

    private void ShowControls()
    {
        if (_mainForm == null || _mainForm.IsDisposed)
        {
            _mainForm = new MainForm(_prankService, _appIcon);
            _mainForm.FormClosed += (_, _) => _mainForm = null;
            _mainForm.Show();
            return;
        }

        _mainForm.WindowState = FormWindowState.Normal;
        _mainForm.Show();
        _mainForm.Activate();
    }

    private void ToggleService()
    {
        if (_prankService.IsRunning)
        {
            _prankService.Stop();
            return;
        }

        try
        {
            _prankService.Start();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Could not start keyboard hook: {ex.Message}",
                "PranKey",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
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
        _mainForm?.Close();
        _prankService.Dispose();
        _trayIcon.Visible = false;
        _trayIcon.Dispose();
        _trayAppIcon.Dispose();
        _appIcon.Dispose();
        base.ExitThreadCore();
    }
}
