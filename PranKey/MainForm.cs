using System;
using System.Drawing;
using System.Windows.Forms;

namespace PranKey;

public sealed partial class MainForm : Form
{
    private readonly KeyboardPrankService? _prankService;
    private readonly Action? _toggleService;
    private readonly EventHandler? _stateChangedHandler;
    private bool _updatingRange;

    public MainForm()
    {
        InitializeComponent();
    }

    public MainForm(KeyboardPrankService prankService, Icon appIcon, Action toggleService) : this()
    {
        _prankService = prankService;
        _toggleService = toggleService;
        _stateChangedHandler = (_, _) => UpdateUi();
        _prankService.StateChanged += _stateChangedHandler;

        Icon = appIcon;

        _minKeysInput.Value = _prankService.MinKeys;
        _maxKeysInput.Value = _prankService.MaxKeys;
        _repeatCheckBox.Checked = _prankService.EnableRepeat;
        _dropCheckBox.Checked = _prankService.EnableDrop;
        _nearbyCheckBox.Checked = _prankService.EnableNearby;

        _minKeysInput.ValueChanged += RangeChanged;
        _maxKeysInput.ValueChanged += RangeChanged;

        _repeatCheckBox.CheckedChanged += (_, _) =>
        {
            _prankService.EnableRepeat = _repeatCheckBox.Checked;
            SettingsStore.Save(_prankService);
        };

        _dropCheckBox.CheckedChanged += (_, _) =>
        {
            _prankService.EnableDrop = _dropCheckBox.Checked;
            SettingsStore.Save(_prankService);
        };

        _nearbyCheckBox.CheckedChanged += (_, _) =>
        {
            _prankService.EnableNearby = _nearbyCheckBox.Checked;
            SettingsStore.Save(_prankService);
        };

        _toggleButton.Click += (_, _) => _toggleService();
        _resetButton.Click += (_, _) => _prankService.ResetCounters();

        UpdateUi();
    }

    private void RangeChanged(object? sender, EventArgs e)
    {
        if (_prankService == null || _updatingRange)
        {
            return;
        }

        _updatingRange = true;
        try
        {
            if (_minKeysInput.Value > _maxKeysInput.Value)
            {
                if (sender == _minKeysInput)
                {
                    _maxKeysInput.Value = _minKeysInput.Value;
                }
                else
                {
                    _minKeysInput.Value = _maxKeysInput.Value;
                }
            }
        }
        finally
        {
            _updatingRange = false;
        }

        _prankService.SetRange((int)_minKeysInput.Value, (int)_maxKeysInput.Value);
        SettingsStore.Save(_prankService);
    }

    private void UpdateUi()
    {
        if (_prankService == null || IsDisposed || Disposing || !IsHandleCreated)
        {
            return;
        }

        if (InvokeRequired)
        {
            BeginInvoke((Action)UpdateUi);
            return;
        }

        bool running = _prankService.IsRunning;
        _statusLabel.Text = running ? "Status: Running" : "Status: Paused";
        _statusLabel.ForeColor = running ? Color.ForestGreen : Color.DarkSlateGray;
        _toggleButton.Text = running ? "Pause" : "Start";

        _progressLabel.Text = $"Keys since last prank: {_prankService.KeysTyped} / {_prankService.NextThreshold}";
        _totalLabel.Text = $"Total pranks: {_prankService.TotalPranks}";
        _lastPrankLabel.Text = $"Last prank: {_prankService.LastPrankSummary}";
    }
}
