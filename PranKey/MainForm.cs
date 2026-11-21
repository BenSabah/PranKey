using System;
using System.Drawing;
using System.Windows.Forms;

namespace PranKey;

public sealed class MainForm : Form
{
    private readonly KeyboardPrankService _prankService;
    private readonly EventHandler _stateChangedHandler;
    private readonly Label _statusLabel;
    private readonly Button _toggleButton;
    private readonly Button _resetButton;
    private readonly NumericUpDown _minKeysInput;
    private readonly NumericUpDown _maxKeysInput;
    private readonly Label _progressLabel;
    private readonly Label _totalLabel;
    private readonly Label _lastPrankLabel;

    public MainForm(KeyboardPrankService prankService)
    {
        _prankService = prankService;
        _stateChangedHandler = (_, _) => UpdateUi();
        _prankService.StateChanged += _stateChangedHandler;

        Text = "PranKey";
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(340, 232);
        Font = new Font("Segoe UI", 9.5f);

        _statusLabel = new Label { Location = new Point(16, 14), Size = new Size(308, 24), Font = new Font("Segoe UI", 10.5f, FontStyle.Bold) };
        var rangeGroup = new GroupBox { Text = "Trigger every N keys (random range)", Location = new Point(16, 46), Size = new Size(308, 66) };
        var minLabel = new Label { Text = "Min:", Location = new Point(16, 30), AutoSize = true };
        _minKeysInput = new NumericUpDown { Location = new Point(54, 26), Size = new Size(76, 26), Minimum = 1, Maximum = 1000, Value = _prankService.MinKeys };
        var maxLabel = new Label { Text = "Max:", Location = new Point(156, 30), AutoSize = true };
        _maxKeysInput = new NumericUpDown { Location = new Point(196, 26), Size = new Size(76, 26), Minimum = 1, Maximum = 1000, Value = _prankService.MaxKeys };
        _minKeysInput.ValueChanged += RangeChanged;
        _maxKeysInput.ValueChanged += RangeChanged;
        rangeGroup.Controls.AddRange(new Control[] { minLabel, _minKeysInput, maxLabel, _maxKeysInput });

        _progressLabel = new Label { Location = new Point(16, 122), Size = new Size(308, 20) };
        _totalLabel = new Label { Location = new Point(16, 144), Size = new Size(308, 20) };
        _lastPrankLabel = new Label { Location = new Point(16, 166), Size = new Size(308, 20) };

        _toggleButton = new Button { Location = new Point(16, 194), Size = new Size(148, 28) };
        _toggleButton.Click += (_, _) => { if (_prankService.IsRunning) _prankService.Stop(); else _prankService.Start(); };
        _resetButton = new Button { Text = "Reset Counters", Location = new Point(176, 194), Size = new Size(148, 28) };
        _resetButton.Click += (_, _) => _prankService.ResetCounters();

        Controls.AddRange(new Control[] { _statusLabel, rangeGroup, _progressLabel, _totalLabel, _lastPrankLabel, _toggleButton, _resetButton });
        UpdateUi();
    }

    private void RangeChanged(object? sender, EventArgs e)
    {
        if (_minKeysInput.Value > _maxKeysInput.Value)
        {
            if (sender == _minKeysInput) _maxKeysInput.Value = _minKeysInput.Value;
            else _minKeysInput.Value = _maxKeysInput.Value;
        }
        _prankService.SetRange((int)_minKeysInput.Value, (int)_maxKeysInput.Value);
    }

    private void UpdateUi()
    {
        if (IsDisposed || Disposing) return;
        if (InvokeRequired) { BeginInvoke((Action)UpdateUi); return; }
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
        if (disposing) _prankService.StateChanged -= _stateChangedHandler;
        base.Dispose(disposing);
    }
}