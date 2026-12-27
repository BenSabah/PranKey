#nullable enable

namespace PranKey;

partial class MainForm
{
    private System.ComponentModel.IContainer? components = null;

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            if (_prankService != null && _stateChangedHandler != null)
            {
                _prankService.StateChanged -= _stateChangedHandler;
            }

            components?.Dispose();
        }

        base.Dispose(disposing);
    }

    #region Windows Form Designer generated code

    private void InitializeComponent()
    {
        this._statusLabel = new System.Windows.Forms.Label();
        this._rangeGroup = new System.Windows.Forms.GroupBox();
        this._minLabel = new System.Windows.Forms.Label();
        this._minKeysInput = new System.Windows.Forms.NumericUpDown();
        this._maxLabel = new System.Windows.Forms.Label();
        this._maxKeysInput = new System.Windows.Forms.NumericUpDown();
        this._prankGroup = new System.Windows.Forms.GroupBox();
        this._repeatCheckBox = new System.Windows.Forms.CheckBox();
        this._dropCheckBox = new System.Windows.Forms.CheckBox();
        this._nearbyCheckBox = new System.Windows.Forms.CheckBox();
        this._progressLabel = new System.Windows.Forms.Label();
        this._totalLabel = new System.Windows.Forms.Label();
        this._lastPrankLabel = new System.Windows.Forms.Label();
        this._toggleButton = new System.Windows.Forms.Button();
        this._resetButton = new System.Windows.Forms.Button();
        this._rangeGroup.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)(this._minKeysInput)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this._maxKeysInput)).BeginInit();
        this._prankGroup.SuspendLayout();
        this.SuspendLayout();
        //
        // _statusLabel
        //
        this._statusLabel.Font = new System.Drawing.Font("Segoe UI", 10.5F, System.Drawing.FontStyle.Bold);
        this._statusLabel.Location = new System.Drawing.Point(16, 14);
        this._statusLabel.Name = "_statusLabel";
        this._statusLabel.Size = new System.Drawing.Size(308, 24);
        this._statusLabel.TabIndex = 0;
        this._statusLabel.Text = "Status: Stopped";
        //
        // _rangeGroup
        //
        this._rangeGroup.Controls.Add(this._minLabel);
        this._rangeGroup.Controls.Add(this._minKeysInput);
        this._rangeGroup.Controls.Add(this._maxLabel);
        this._rangeGroup.Controls.Add(this._maxKeysInput);
        this._rangeGroup.Location = new System.Drawing.Point(16, 46);
        this._rangeGroup.Name = "_rangeGroup";
        this._rangeGroup.Size = new System.Drawing.Size(308, 66);
        this._rangeGroup.TabIndex = 1;
        this._rangeGroup.TabStop = false;
        this._rangeGroup.Text = "Trigger every N keys (random range)";
        //
        // _minLabel
        //
        this._minLabel.AutoSize = true;
        this._minLabel.Location = new System.Drawing.Point(16, 30);
        this._minLabel.Name = "_minLabel";
        this._minLabel.Size = new System.Drawing.Size(32, 17);
        this._minLabel.TabIndex = 0;
        this._minLabel.Text = "Min:";
        //
        // _minKeysInput
        //
        this._minKeysInput.Location = new System.Drawing.Point(54, 26);
        this._minKeysInput.Maximum = new decimal(new int[] { 1000, 0, 0, 0 });
        this._minKeysInput.Minimum = new decimal(new int[] { 1, 0, 0, 0 });
        this._minKeysInput.Name = "_minKeysInput";
        this._minKeysInput.Size = new System.Drawing.Size(76, 24);
        this._minKeysInput.TabIndex = 1;
        this._minKeysInput.Value = new decimal(new int[] { 50, 0, 0, 0 });
        //
        // _maxLabel
        //
        this._maxLabel.AutoSize = true;
        this._maxLabel.Location = new System.Drawing.Point(156, 30);
        this._maxLabel.Name = "_maxLabel";
        this._maxLabel.Size = new System.Drawing.Size(35, 17);
        this._maxLabel.TabIndex = 2;
        this._maxLabel.Text = "Max:";
        //
        // _maxKeysInput
        //
        this._maxKeysInput.Location = new System.Drawing.Point(196, 26);
        this._maxKeysInput.Maximum = new decimal(new int[] { 1000, 0, 0, 0 });
        this._maxKeysInput.Minimum = new decimal(new int[] { 1, 0, 0, 0 });
        this._maxKeysInput.Name = "_maxKeysInput";
        this._maxKeysInput.Size = new System.Drawing.Size(76, 24);
        this._maxKeysInput.TabIndex = 3;
        this._maxKeysInput.Value = new decimal(new int[] { 70, 0, 0, 0 });
        //
        // _prankGroup
        //
        this._prankGroup.Controls.Add(this._repeatCheckBox);
        this._prankGroup.Controls.Add(this._dropCheckBox);
        this._prankGroup.Controls.Add(this._nearbyCheckBox);
        this._prankGroup.Location = new System.Drawing.Point(16, 120);
        this._prankGroup.Name = "_prankGroup";
        this._prankGroup.Size = new System.Drawing.Size(308, 102);
        this._prankGroup.TabIndex = 2;
        this._prankGroup.TabStop = false;
        this._prankGroup.Text = "Enabled pranks (picked at random)";
        //
        // _repeatCheckBox
        //
        this._repeatCheckBox.Checked = true;
        this._repeatCheckBox.CheckState = System.Windows.Forms.CheckState.Checked;
        this._repeatCheckBox.Location = new System.Drawing.Point(16, 24);
        this._repeatCheckBox.Name = "_repeatCheckBox";
        this._repeatCheckBox.Size = new System.Drawing.Size(276, 22);
        this._repeatCheckBox.TabIndex = 0;
        this._repeatCheckBox.Text = "Repeat key (double-tap)";
        this._repeatCheckBox.UseVisualStyleBackColor = true;
        //
        // _dropCheckBox
        //
        this._dropCheckBox.Location = new System.Drawing.Point(16, 48);
        this._dropCheckBox.Name = "_dropCheckBox";
        this._dropCheckBox.Size = new System.Drawing.Size(276, 22);
        this._dropCheckBox.TabIndex = 1;
        this._dropCheckBox.Text = "Miss key (swallow keypress)";
        this._dropCheckBox.UseVisualStyleBackColor = true;
        //
        // _nearbyCheckBox
        //
        this._nearbyCheckBox.Location = new System.Drawing.Point(16, 72);
        this._nearbyCheckBox.Name = "_nearbyCheckBox";
        this._nearbyCheckBox.Size = new System.Drawing.Size(276, 22);
        this._nearbyCheckBox.TabIndex = 2;
        this._nearbyCheckBox.Text = "Nearby key typo (e.g. e -> r)";
        this._nearbyCheckBox.UseVisualStyleBackColor = true;
        //
        // _progressLabel
        //
        this._progressLabel.Location = new System.Drawing.Point(16, 232);
        this._progressLabel.Name = "_progressLabel";
        this._progressLabel.Size = new System.Drawing.Size(308, 20);
        this._progressLabel.TabIndex = 3;
        this._progressLabel.Text = "Keys since last prank: 0 / 0";
        //
        // _totalLabel
        //
        this._totalLabel.Location = new System.Drawing.Point(16, 254);
        this._totalLabel.Name = "_totalLabel";
        this._totalLabel.Size = new System.Drawing.Size(308, 20);
        this._totalLabel.TabIndex = 4;
        this._totalLabel.Text = "Total pranks: 0";
        //
        // _lastPrankLabel
        //
        this._lastPrankLabel.Location = new System.Drawing.Point(16, 276);
        this._lastPrankLabel.Name = "_lastPrankLabel";
        this._lastPrankLabel.Size = new System.Drawing.Size(308, 20);
        this._lastPrankLabel.TabIndex = 5;
        this._lastPrankLabel.Text = "Last prank: -";
        //
        // _toggleButton
        //
        this._toggleButton.Location = new System.Drawing.Point(16, 304);
        this._toggleButton.Name = "_toggleButton";
        this._toggleButton.Size = new System.Drawing.Size(148, 28);
        this._toggleButton.TabIndex = 6;
        this._toggleButton.Text = "Start";
        this._toggleButton.UseVisualStyleBackColor = true;
        //
        // _resetButton
        //
        this._resetButton.Location = new System.Drawing.Point(176, 304);
        this._resetButton.Name = "_resetButton";
        this._resetButton.Size = new System.Drawing.Size(148, 28);
        this._resetButton.TabIndex = 7;
        this._resetButton.Text = "Reset Counters";
        this._resetButton.UseVisualStyleBackColor = true;
        //
        // MainForm
        //
        this.AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
        this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
        this.ClientSize = new System.Drawing.Size(340, 342);
        this.Controls.Add(this._statusLabel);
        this.Controls.Add(this._rangeGroup);
        this.Controls.Add(this._prankGroup);
        this.Controls.Add(this._progressLabel);
        this.Controls.Add(this._totalLabel);
        this.Controls.Add(this._lastPrankLabel);
        this.Controls.Add(this._toggleButton);
        this.Controls.Add(this._resetButton);
        this.Font = new System.Drawing.Font("Segoe UI", 9.5F);
        this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedSingle;
        this.MaximizeBox = false;
        this.Name = "MainForm";
        this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
        this.Text = "PranKey";
        this._rangeGroup.ResumeLayout(false);
        this._rangeGroup.PerformLayout();
        ((System.ComponentModel.ISupportInitialize)(this._minKeysInput)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this._maxKeysInput)).EndInit();
        this._prankGroup.ResumeLayout(false);
        this.ResumeLayout(false);
    }

    #endregion

    private System.Windows.Forms.Label _statusLabel = null!;
    private System.Windows.Forms.GroupBox _rangeGroup = null!;
    private System.Windows.Forms.Label _minLabel = null!;
    private System.Windows.Forms.NumericUpDown _minKeysInput = null!;
    private System.Windows.Forms.Label _maxLabel = null!;
    private System.Windows.Forms.NumericUpDown _maxKeysInput = null!;
    private System.Windows.Forms.GroupBox _prankGroup = null!;
    private System.Windows.Forms.CheckBox _repeatCheckBox = null!;
    private System.Windows.Forms.CheckBox _dropCheckBox = null!;
    private System.Windows.Forms.CheckBox _nearbyCheckBox = null!;
    private System.Windows.Forms.Label _progressLabel = null!;
    private System.Windows.Forms.Label _totalLabel = null!;
    private System.Windows.Forms.Label _lastPrankLabel = null!;
    private System.Windows.Forms.Button _toggleButton = null!;
    private System.Windows.Forms.Button _resetButton = null!;
}
