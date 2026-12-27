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
        using var singleInstance = new Mutex(initiallyOwned: true, @"Local\PranKey.SingleInstance", out bool isNewInstance);
        if (!isNewInstance)
        {
            return;
        }

        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        SynchronizationContext.SetSynchronizationContext(new WindowsFormsSynchronizationContext());
        Application.Run(new PrankApplicationContext());
    }
}

internal sealed class PrankApplicationContext : ApplicationContext
{
    private readonly KeyboardPrankService _prankService;
    private readonly EventHandler _stateChangedHandler;
    private readonly Icon _appIcon;
    private readonly Icon _trayAppIcon;
    private readonly ContextMenuStrip _trayMenu;
    private readonly NotifyIcon _trayIcon;
    private readonly ToolStripMenuItem _toggleItem;
    private MainForm? _mainForm;
    private string _lastTrayText = string.Empty;
    private bool _exiting;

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

        _trayMenu = new ContextMenuStrip();
        var showItem = new ToolStripMenuItem("Show Controls", null, (_, _) => ShowControls());
        _toggleItem = new ToolStripMenuItem("Pause", null, (_, _) => ToggleService());
        var exitItem = new ToolStripMenuItem("Exit", null, (_, _) => ExitThread());
        _trayMenu.Items.AddRange(new ToolStripItem[] { showItem, _toggleItem, new ToolStripSeparator(), exitItem });

        _trayIcon = new NotifyIcon
        {
            Text = "PranKey",
            Icon = _trayAppIcon,
            ContextMenuStrip = _trayMenu,
            Visible = true
        };
        _trayIcon.DoubleClick += (_, _) => ShowControls();

        _stateChangedHandler = (_, _) => UpdateTray();
        _prankService.StateChanged += _stateChangedHandler;

        try
        {
            _prankService.Start();
        }
        catch (Exception ex)
        {
            UpdateTray();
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
            _mainForm = new MainForm(_prankService, _appIcon, ToggleService);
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
                _mainForm,
                $"Could not start keyboard hook: {ex.Message}",
                "PranKey",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }

    private void UpdateTray()
    {
        if (_exiting)
        {
            return;
        }

        bool running = _prankService.IsRunning;
        string toggleText = running ? "Pause" : "Start";
        if (!string.Equals(_toggleItem.Text, toggleText, StringComparison.Ordinal))
        {
            _toggleItem.Text = toggleText;
        }

        string text = running
            ? $"PranKey ({_prankService.KeysTyped}/{_prankService.NextThreshold})"
            : "PranKey (Paused)";

        if (!string.Equals(text, _lastTrayText, StringComparison.Ordinal))
        {
            _lastTrayText = text;
            _trayIcon.Text = text;
        }
    }

    protected override void ExitThreadCore()
    {
        _exiting = true;
        _prankService.StateChanged -= _stateChangedHandler;
        _mainForm?.Close();
        _prankService.Dispose();
        _trayIcon.Visible = false;
        _trayIcon.Dispose();
        _trayMenu.Dispose();
        _trayAppIcon.Dispose();
        _appIcon.Dispose();
        base.ExitThreadCore();
    }
}
