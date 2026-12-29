#nullable enable

namespace MoniVCP
{
    partial class ControlCardForm
    {
        /// <summary>
        ///  Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer? components = null;

        #region Windows Form Designer generated code

        /// <summary>
        ///  Required method for Designer support - do not modify
        ///  the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            components = new System.ComponentModel.Container();
            _toolTip = new ToolTip(components);
            _statusBadge = new TacticalStatusBadge();
            _monitorPanel = new TacticalBentoPanel();
            _monitorScrollHost = new Panel();
            _powerCard = new TacticalPowerCard();
            _inputPanel = new TacticalBentoPanel();
            _refreshButton = new TacticalSmallButton();
            _settingsPanel = new TacticalBentoPanel();
            _settingsBackButton = new TacticalSmallButton();
            _resetHotkeysButton = new TacticalSmallButton();
            _loggingToggle = new TacticalToggleRow();
            _settingsButton = new TacticalSmallButton();
            _logButton = new TacticalSmallButton();
            _exitButton = new TacticalSmallButton();
            _monitorPanel.SuspendLayout();
            _inputPanel.SuspendLayout();
            _settingsPanel.SuspendLayout();
            SuspendLayout();
            // 
            // _toolTip
            // 
            _toolTip.InitialDelay = 250;
            _toolTip.ReshowDelay = 120;
            // 
            // _statusBadge
            // 
            _statusBadge.Location = new Point(366, 14);
            _statusBadge.Name = "_statusBadge";
            _statusBadge.Size = new Size(98, 22);
            _statusBadge.TabIndex = 0;
            _statusBadge.Text = "DDC // LIVE";
            // 
            // _monitorPanel
            // 
            _monitorPanel.Controls.Add(_monitorScrollHost);
            _monitorPanel.Location = new Point(16, 48);
            _monitorPanel.Name = "_monitorPanel";
            _monitorPanel.Size = new Size(295, 156);
            _monitorPanel.TabIndex = 1;
            // 
            // _monitorScrollHost
            // 
            _monitorScrollHost.AutoScroll = true;
            _monitorScrollHost.BackColor = Color.FromArgb(23, 27, 33);
            _monitorScrollHost.Location = new Point(12, 36);
            _monitorScrollHost.Name = "_monitorScrollHost";
            _monitorScrollHost.Size = new Size(271, 100);
            _monitorScrollHost.TabIndex = 0;
            // 
            // _powerCard
            // 
            _powerCard.Location = new Point(321, 48);
            _powerCard.Name = "_powerCard";
            _powerCard.Size = new Size(143, 156);
            _powerCard.TabIndex = 2;
            // 
            // _inputPanel
            // 
            _inputPanel.Controls.Add(_refreshButton);
            _inputPanel.Location = new Point(16, 214);
            _inputPanel.Name = "_inputPanel";
            _inputPanel.Size = new Size(448, 220);
            _inputPanel.TabIndex = 3;
            // 
            // _refreshButton
            // 
            _refreshButton.Location = new Point(340, 8);
            _refreshButton.Name = "_refreshButton";
            _refreshButton.Size = new Size(96, 26);
            _refreshButton.TabIndex = 0;
            _refreshButton.Text = "重新偵測";
            // 
            // _settingsPanel
            // 
            _settingsPanel.Controls.Add(_settingsBackButton);
            _settingsPanel.Controls.Add(_resetHotkeysButton);
            _settingsPanel.Controls.Add(_loggingToggle);
            _settingsPanel.Location = new Point(16, 48);
            _settingsPanel.Name = "_settingsPanel";
            _settingsPanel.Size = new Size(448, 386);
            _settingsPanel.TabIndex = 4;
            _settingsPanel.Visible = false;
            // 
            // _settingsBackButton
            // 
            _settingsBackButton.Location = new Point(370, 8);
            _settingsBackButton.Name = "_settingsBackButton";
            _settingsBackButton.Size = new Size(66, 26);
            _settingsBackButton.TabIndex = 0;
            _settingsBackButton.Text = "返回";
            // 
            // _resetHotkeysButton
            // 
            _resetHotkeysButton.Location = new Point(350, 44);
            _resetHotkeysButton.Name = "_resetHotkeysButton";
            _resetHotkeysButton.Size = new Size(86, 24);
            _resetHotkeysButton.TabIndex = 1;
            _resetHotkeysButton.Text = "重設預設";
            // 
            // _loggingToggle
            // 
            _loggingToggle.Location = new Point(12, 330);
            _loggingToggle.Name = "_loggingToggle";
            _loggingToggle.Size = new Size(424, 42);
            _loggingToggle.TabIndex = 2;
            _loggingToggle.Text = "啟用 DDC.log 日誌記錄";
            // 
            // _settingsButton
            // 
            _settingsButton.Location = new Point(252, 444);
            _settingsButton.Name = "_settingsButton";
            _settingsButton.Size = new Size(62, 24);
            _settingsButton.TabIndex = 5;
            _settingsButton.Text = "設定";
            // 
            // _logButton
            // 
            _logButton.Location = new Point(320, 444);
            _logButton.Name = "_logButton";
            _logButton.Size = new Size(78, 24);
            _logButton.TabIndex = 6;
            _logButton.Text = "DDC.log";
            // 
            // _exitButton
            // 
            _exitButton.Location = new Point(404, 444);
            _exitButton.Name = "_exitButton";
            _exitButton.Size = new Size(60, 24);
            _exitButton.TabIndex = 7;
            _exitButton.Text = "結束";
            // 
            // ControlCardForm
            // 
            AutoScaleMode = AutoScaleMode.None;
            BackColor = Color.FromArgb(15, 18, 22);
            ClientSize = new Size(480, 480);
            Controls.Add(_statusBadge);
            Controls.Add(_monitorPanel);
            Controls.Add(_powerCard);
            Controls.Add(_inputPanel);
            Controls.Add(_settingsPanel);
            Controls.Add(_settingsButton);
            Controls.Add(_logButton);
            Controls.Add(_exitButton);
            DoubleBuffered = true;
            FormBorderStyle = FormBorderStyle.None;
            KeyPreview = true;
            Name = "ControlCardForm";
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            Text = "MoniVCP";
            TopMost = true;
            _monitorPanel.ResumeLayout(false);
            _inputPanel.ResumeLayout(false);
            _settingsPanel.ResumeLayout(false);
            ResumeLayout(false);
        }

        #endregion

        private ToolTip _toolTip = null!;
        private TacticalStatusBadge _statusBadge = null!;
        private TacticalBentoPanel _monitorPanel = null!;
        private Panel _monitorScrollHost = null!;
        private TacticalPowerCard _powerCard = null!;
        private TacticalBentoPanel _inputPanel = null!;
        private TacticalSmallButton _refreshButton = null!;
        private TacticalBentoPanel _settingsPanel = null!;
        private TacticalSmallButton _settingsBackButton = null!;
        private TacticalSmallButton _resetHotkeysButton = null!;
        private TacticalToggleRow _loggingToggle = null!;
        private TacticalSmallButton _settingsButton = null!;
        private TacticalSmallButton _logButton = null!;
        private TacticalSmallButton _exitButton = null!;
    }
}
