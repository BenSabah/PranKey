using System;
using System.Drawing;
using System.Windows.Forms;

namespace PranKey;

public sealed class MainForm : Form
{
    private readonly KeyboardPrankService _prankService;
    private readonly Action _toggleService;
    private readonly EventHandler _stateChangedHandler;
    private readonly Font _bodyFont;
    private readonly Font _statusFont;
    private readonly Label _statusLabel;
    private readonly Button _toggleButton;
    private readonly Button _resetButton;
    private readonly NumericUpDown _minKeysInput;
    private readonly NumericUpDown _maxKeysInput;
    private readonly CheckBox _repeatCheckBox;
    private readonly CheckBox _dropCheckBox;
    private readonly CheckBox _nearbyCheckBox;
    private readonly Label _progressLabel;
    private readonly Label _totalLabel;
    private readonly Label _lastPrankLabel;
    private bool _updatingRange;

    public MainForm(KeyboardPrankService prankService, Icon appIcon, Action toggleService)
    {
        _prankService = prankService;
        _toggleService = toggleService;
        _stateChangedHandler = (_, _) => UpdateUi();
        _prankService.StateChanged += _stateChangedHandler;

        _bodyFont = new Font("Segoe UI", 9.5f);
        _statusFont = new Font("Segoe UI", 10.5f, FontStyle.Bold);

        SuspendLayout();
        AutoScaleDimensions = new SizeF(96f, 96f);
        AutoScaleMode = AutoScaleMode.Dpi;

        Text = "PranKey";
        Icon = appIcon;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(340, 342);
        Font = _bodyFont;

        _statusLabel = new Label
        {
            Location = new Point(16, 14),
            Size = new Size(308, 24),
            Font = _statusFont,
            Text = "Status: Stopped"
        };

        var rangeGroup = new GroupBox
        {
            Text = "Trigger every N keys (random range)",
            Location = new Point(16, 46),
            Size = new Size(308, 66)
        };

        var minLabel = new Label
        {
            Text = "Min:",
            Location = new Point(16, 30),
            AutoSize = true
        };

        _minKeysInput = new NumericUpDown
        {
            Location = new Point(54, 26),
            Size = new Size(76, 26),
            Minimum = 1,
            Maximum = 1000,
            Value = _prankService.MinKeys
        };

        var maxLabel = new Label
        {
            Text = "Max:",
            Location = new Point(156, 30),
            AutoSize = true
        };

        _maxKeysInput = new NumericUpDown
        {
            Location = new Point(196, 26),
            Size = new Size(76, 26),
            Minimum = 1,
            Maximum = 1000,
            Value = _prankService.MaxKeys
        };

        _minKeysInput.ValueChanged += RangeChanged;
        _maxKeysInput.ValueChanged += RangeChanged;

        rangeGroup.Controls.AddRange(new Control[] { minLabel, _minKeysInput, maxLabel, _maxKeysInput });

        var prankGroup = new GroupBox
        {
            Text = "Enabled pranks (picked at random)",
            Location = new Point(16, 120),
            Size = new Size(308, 102)
        };

        _repeatCheckBox = new CheckBox
        {
            Text = "Repeat key (double-tap)",
            Location = new Point(16, 24),
            Size = new Size(276, 22),
            Checked = _prankService.EnableRepeat
        };
        _repeatCheckBox.CheckedChanged += (_, _) =>
        {
            _prankService.EnableRepeat = _repeatCheckBox.Checked;
            SettingsStore.Save(_prankService);
        };

        _dropCheckBox = new CheckBox
        {
            Text = "Miss key (swallow keypress)",
            Location = new Point(16, 48),
            Size = new Size(276, 22),
            Checked = _prankService.EnableDrop
        };
        _dropCheckBox.CheckedChanged += (_, _) =>
        {
            _prankService.EnableDrop = _dropCheckBox.Checked;
            SettingsStore.Save(_prankService);
        };

        _nearbyCheckBox = new CheckBox
        {
            Text = "Nearby key typo (e.g. e -> r)",
            Location = new Point(16, 72),
            Size = new Size(276, 22),
            Checked = _prankService.EnableNearby
        };
        _nearbyCheckBox.CheckedChanged += (_, _) =>
        {
            _prankService.EnableNearby = _nearbyCheckBox.Checked;
            SettingsStore.Save(_prankService);
        };

        prankGroup.Controls.AddRange(new Control[] { _repeatCheckBox, _dropCheckBox, _nearbyCheckBox });

        _progressLabel = new Label
        {
            Location = new Point(16, 232),
            Size = new Size(308, 20),
            Text = "Keys since last prank: 0 / 0"
        };

        _totalLabel = new Label
        {
            Location = new Point(16, 254),
            Size = new Size(308, 20),
            Text = "Total pranks: 0"
        };

        _lastPrankLabel = new Label
        {
            Location = new Point(16, 276),
            Size = new Size(308, 20),
            Text = "Last prank: -"
        };

        _toggleButton = new Button
        {
            Text = "Start",
            Location = new Point(16, 304),
            Size = new Size(148, 28)
        };
        _toggleButton.Click += (_, _) => _toggleService();

        _resetButton = new Button
        {
            Text = "Reset Counters",
            Location = new Point(176, 304),
            Size = new Size(148, 28)
        };
        _resetButton.Click += (_, _) => _prankService.ResetCounters();

        Controls.AddRange(new Control[]
        {
            _statusLabel,
            rangeGroup,
            prankGroup,
            _progressLabel,
            _totalLabel,
            _lastPrankLabel,
            _toggleButton,
            _resetButton
        });

        ResumeLayout(false);
        PerformLayout();
        UpdateUi();
    }

    private void RangeChanged(object? sender, EventArgs e)
    {
        if (_updatingRange)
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
        if (IsDisposed || Disposing || !IsHandleCreated)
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

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _prankService.StateChanged -= _stateChangedHandler;
            _statusFont.Dispose();
            _bodyFont.Dispose();
        }

        base.Dispose(disposing);
    }
}
