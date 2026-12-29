namespace MoniVCP
{
    internal partial class ControlCardForm : Form
    {
        private readonly HighFpsAnimator _animator;

        // Header controls (brand text & "///" painted directly for crisp High-DPI)
        private readonly List<TacticalThemeSwatch> _themeSwatches = new();

        // Main view dynamic controls
        private readonly List<TacticalMonitorRow> _monitorRows = new();
        private readonly List<TacticalInputTile> _inputTiles = new();
        private readonly List<TacticalGhostSlot> _ghostSlots = new();

        // In-card Settings view dynamic controls
        private readonly List<TacticalKeySlotButton> _keySlotButtons = new();

        private Font _fontTitle = null!;
        private Font _fontSection = null!;
        private Font _fontBodyBold = null!;
        private Font _fontMono = null!;
        private Font _fontMonoBold = null!;

        private ThemePresetId _activePresetId;
        private TacticalPalette _palette;
        private List<DDC.MonitorInfo> _monitors = new();
        private string? _selectedDevicePath;
        private uint? _activeInputCode;
        private string _powerHotkeyHint = "Shift+Esc";
        private IReadOnlyDictionary<uint, string> _hotkeyHints = new Dictionary<uint, string>();
        private HotkeySettings _hotkeySettings;
        private bool _enableLogging;
        private bool _isRefreshing;
        private bool _isSettingsOpen;
        private int _recordingSlotIndex = -1;
        private long _lastDeactivatedTick;
        private int _entranceAnimToken;
        private int _themeAnimToken;
        private int _dwmDarkTemp;

        public event Action<string?>? MonitorSelected;
        public event Action<uint>? InputSelected;
        public event Action? PowerRequested;
        public event Action? RefreshRequested;
        public event Action? OpenLogRequested;
        public event Action? ExitRequested;
        public event Action<ThemePresetId>? ThemePresetChanged;
        public event Action<HotkeySettings>? HotkeySettingsChanged;
        public event Action<bool>? LoggingToggled;
        public event Action<int, bool>? SlotRecordingRequested; // (slotIndex, start=true / cancel=false)

        public bool WasJustDismissed => Environment.TickCount64 - _lastDeactivatedTick < 250;

        protected override CreateParams CreateParams
        {
            get
            {
                var cp = base.CreateParams;
                if (!DesignMode)
                {
                    cp.ExStyle |= DDCNative.WS_EX_TOOLWINDOW;
                }
                return cp;
            }
        }

        public ControlCardForm()
            : this(ThemePresetId.D3, HotkeySettings.CreateDefault(), true)
        {
        }

        public ControlCardForm(ThemePresetId initialPreset, HotkeySettings initialHotkeys, bool initialLogging)
        {
            InitializeComponent();

            _activePresetId = initialPreset;
            _hotkeySettings = initialHotkeys.Clone();
            _enableLogging = initialLogging;
            _palette = ThemeManager.GetPalette(_activePresetId);

            _animator = new HighFpsAnimator(this);

            RebuildFonts();

            foreach (var preset in ThemeManager.Presets)
            {
                var swatch = new TacticalThemeSwatch
                {
                    PresetId = preset.Id,
                    Selected = preset.Id == _activePresetId,
                    SwatchColor = _palette.IsDark ? preset.Dark.AccentGlow : preset.Light.Accent
                };
                swatch.AttachAnimator(_animator);
                swatch.Click += ThemeSwatch_Click;
                _toolTip.SetToolTip(swatch, preset.DisplayName);
                _themeSwatches.Add(swatch);
                Controls.Add(swatch);
            }

            // Monitor panel (Left Bento)
            _monitorPanel.HeaderRightText = "DISPLAY";

            // Power card (Right Bento — clean, zero diagonal slashes)
            _powerCard.AttachAnimator(_animator);
            _powerCard.Click += (s, e) => PowerRequested?.Invoke();

            // Input Sources panel (Fixed 2x3 min, expands up to 2x6+)
            _refreshButton.IconKind = TacticalIconKind.Refresh;
            _refreshButton.Filled = true;
            _refreshButton.AttachAnimator(_animator);
            _refreshButton.Click += (s, e) => RefreshRequested?.Invoke();

            // In-card Settings Panel
            _settingsPanel.HeaderLeftText = "偏好設定";
            _settingsPanel.Paint += SettingsPanel_PaintSectionLabels;

            _settingsBackButton.IconKind = TacticalIconKind.ArrowBack;
            _settingsBackButton.Filled = true;
            _settingsBackButton.AttachAnimator(_animator);
            _settingsBackButton.Click += (s, e) => ToggleSettingsView(false);

            for (int slot = 0; slot <= AppSettings.MaxInputHotkeySlots; slot++)
            {
                var btn = new TacticalKeySlotButton
                {
                    SlotIndex = slot,
                    SlotTitle = slot == 0 ? "螢幕電源" : $"輸入順位 {slot}",
                    KeyDisplay = GetSlotKeyDisplay(slot)
                };
                btn.AttachAnimator(_animator);
                btn.Click += KeySlotButton_Click;
                btn.ClearRequested += KeySlotButton_ClearRequested;
                _toolTip.SetToolTip(btn, "左鍵：錄製修飾鍵 + 按鍵\n右鍵：清除綁定");
                _keySlotButtons.Add(btn);
                _settingsPanel.Controls.Add(btn);
            }

            _resetHotkeysButton.IconKind = TacticalIconKind.Refresh;
            _resetHotkeysButton.Filled = true;
            _resetHotkeysButton.AttachAnimator(_animator);
            _resetHotkeysButton.Click += ResetHotkeysButton_Click;

            _loggingToggle.Checked = _enableLogging;
            _loggingToggle.AttachAnimator(_animator);
            _loggingToggle.Click += LoggingToggle_Click;

            // Footer buttons
            _settingsButton.IconKind = TacticalIconKind.Settings;
            _settingsButton.Filled = false;
            _settingsButton.AttachAnimator(_animator);
            _settingsButton.Click += (s, e) => ToggleSettingsView(!_isSettingsOpen);

            _logButton.IconKind = TacticalIconKind.LogFile;
            _logButton.Filled = false;
            _logButton.AttachAnimator(_animator);
            _logButton.Click += (s, e) => OpenLogRequested?.Invoke();

            _exitButton.IconKind = TacticalIconKind.CloseApp;
            _exitButton.Filled = false;
            _exitButton.IsDanger = true;
            _exitButton.AttachAnimator(_animator);
            _exitButton.Click += (s, e) => ExitRequested?.Invoke();

            ApplyFontReferences();
            ApplyPaletteImmediate(_palette);
        }

        private int S(float px) => (int)Math.Round(px * (DeviceDpi / 96f));

        private void RebuildFonts()
        {
            var old = new[] { _fontTitle, _fontSection, _fontBodyBold, _fontMono, _fontMonoBold };

            _fontTitle = new Font("Segoe UI", 12F, FontStyle.Bold, GraphicsUnit.Point);
            _fontSection = new Font("微軟正黑體", 9F, FontStyle.Bold, GraphicsUnit.Point);
            _fontBodyBold = new Font("Segoe UI", 9.5F, FontStyle.Bold, GraphicsUnit.Point);
            _fontMono = new Font("Consolas", 8.25F, FontStyle.Regular, GraphicsUnit.Point);
            _fontMonoBold = new Font("Consolas", 8.5F, FontStyle.Bold, GraphicsUnit.Point);

            foreach (var f in old)
                f?.Dispose();
        }

        private void ApplyFontReferences()
        {
            _statusBadge.MonoFont = _fontMonoBold;
            _monitorPanel.HeaderLeftFont = _fontSection;
            _monitorPanel.HeaderRightFont = _fontMono;
            _inputPanel.HeaderLeftFont = _fontSection;
            _settingsPanel.HeaderLeftFont = _fontSection;

            _powerCard.TitleFont = _fontSection;
            _powerCard.MonoFont = _fontMono;
            _refreshButton.SharedFont = _fontSection;
            _settingsBackButton.SharedFont = _fontSection;
            _resetHotkeysButton.SharedFont = _fontSection;
            _settingsButton.SharedFont = _fontMono;
            _logButton.SharedFont = _fontMono;
            _exitButton.SharedFont = _fontMono;
            _loggingToggle.TitleFont = _fontSection;
            _loggingToggle.MonoFont = _fontMonoBold;

            foreach (var swatch in _themeSwatches) swatch.MonoFont = _fontMono;
            foreach (var slot in _keySlotButtons)
            {
                slot.TitleFont = _fontSection;
                slot.MonoFont = _fontMono;
            }
            foreach (var row in _monitorRows)
            {
                row.SharedFont = _fontBodyBold;
                row.BadgeFont = _fontMonoBold;
            }
            foreach (var tile in _inputTiles)
            {
                tile.TitleFont = _fontBodyBold;
                tile.MonoFont = _fontMono;
            }
            foreach (var ghost in _ghostSlots) ghost.MonoFont = _fontMono;
        }

        private void ApplyPaletteImmediate(TacticalPalette palette)
        {
            _palette = palette;
            BackColor = palette.Surface;

            void SkinPanel(TacticalBentoPanel p)
            {
                p.FillColor = palette.Card;
                p.BorderColor = palette.Border;
                p.HeaderLeftColor = palette.Muted;
                p.HeaderRightColor = Color.FromArgb(180, palette.Muted);
                p.ChamferSize = S(12);
                p.Invalidate();
            }

            SkinPanel(_monitorPanel);
            SkinPanel(_inputPanel);
            SkinPanel(_settingsPanel);
            _monitorScrollHost.BackColor = palette.Card;

            foreach (var swatch in _themeSwatches)
            {
                var preset = ThemeManager.GetPreset(swatch.PresetId);
                swatch.SwatchColor = palette.IsDark ? preset.Dark.AccentGlow : preset.Light.Accent;
                swatch.Selected = swatch.PresetId == _activePresetId;
                swatch.ApplyTheme(palette);
            }

            foreach (var row in _monitorRows) row.ApplyTheme(palette);
            foreach (var tile in _inputTiles) tile.ApplyTheme(palette);
            foreach (var ghost in _ghostSlots) ghost.ApplyTheme(palette);
            foreach (var slot in _keySlotButtons) slot.ApplyTheme(palette);

            _powerCard.ApplyTheme(palette);
            _refreshButton.ApplyTheme(palette);
            _settingsBackButton.ApplyTheme(palette);
            _resetHotkeysButton.ApplyTheme(palette);
            _loggingToggle.ApplyTheme(palette);
            _settingsButton.ApplyTheme(palette);
            _logButton.ApplyTheme(palette);
            _exitButton.ApplyTheme(palette);

            UpdateStatusBadgeColors();

            if (IsHandleCreated && !DesignMode)
            {
                _dwmDarkTemp = palette.IsDark ? 1 : 0;
                _ = DDCNative.DwmSetWindowAttribute(Handle, DDCNative.DWMWA_USE_IMMERSIVE_DARK_MODE, ref _dwmDarkTemp, sizeof(int));
            }

            Invalidate();
        }

        public void SyncSystemTheme()
        {
            var target = ThemeManager.GetPalette(_activePresetId);
            AnimateThemeTo(target);
        }

        private void AnimateThemeTo(TacticalPalette target)
        {
            var start = _palette;
            int myToken = Interlocked.Increment(ref _themeAnimToken);
            double elapsed = 0;
            const double duration = 0.18;

            _animator.Run(dt =>
            {
                if (myToken != Volatile.Read(ref _themeAnimToken))
                    return false;

                elapsed += dt;
                float rawT = (float)Math.Clamp(elapsed / duration, 0.0, 1.0);
                float eased = 1f - MathF.Pow(1f - rawT, 3f);

                ApplyPaletteImmediate(TacticalPalette.Lerp(start, target, eased));

                if (rawT >= 1f)
                {
                    if (IsHandleCreated)
                        ThemeManager.ApplyWindowChrome(Handle, target);
                    return false;
                }
                return true;
            });
        }

        public void SetRefreshing(bool isRefreshing)
        {
            _isRefreshing = isRefreshing;
            _refreshButton.IsBusy = isRefreshing;
            _refreshButton.Text = isRefreshing ? "偵測中..." : "重新偵測";
            UpdateContentAndLayout();
        }

        public void UpdateRecordingPreview(string previewText)
        {
            if (_recordingSlotIndex >= 0 && _recordingSlotIndex < _keySlotButtons.Count)
            {
                _keySlotButtons[_recordingSlotIndex].PreviewText = previewText;
            }
        }

        public void CompleteSlotRecording(HotkeyCombo? combo, bool cancelled)
        {
            int slotIndex = _recordingSlotIndex;
            _recordingSlotIndex = -1;
            foreach (var b in _keySlotButtons) b.Recording = false;

            if (cancelled || combo == null || slotIndex < 0)
                return;

            AssignComboToSlot(slotIndex, combo);
        }

        public void UpdateState(
            List<DDC.MonitorInfo> monitors,
            string? selectedDevicePath,
            string powerHotkeyHint,
            IReadOnlyDictionary<uint, string> hotkeyHints,
            HotkeySettings hotkeySettings,
            bool enableLogging)
        {
            _monitors = monitors;
            _selectedDevicePath = selectedDevicePath;
            _powerHotkeyHint = powerHotkeyHint;
            _hotkeyHints = hotkeyHints;
            _hotkeySettings = hotkeySettings.Clone();
            _enableLogging = enableLogging;

            _powerCard.HotkeyHint = powerHotkeyHint;
            _powerCard.Invalidate();

            RefreshKeySlotDisplays();
            _loggingToggle.Checked = _enableLogging;
            _logButton.Enabled = _enableLogging || File.Exists(Logger.LogFilePath);

            UpdateContentAndLayout();
        }

        private void RefreshKeySlotDisplays()
        {
            for (int i = 0; i < _keySlotButtons.Count; i++)
            {
                _keySlotButtons[i].KeyDisplay = GetSlotKeyDisplay(i);
                _keySlotButtons[i].Invalidate();
            }
        }

        public void ShowNearTray()
        {
            var latest = ThemeManager.GetPalette(_activePresetId);
            if (latest.IsDark != _palette.IsDark)
            {
                ApplyPaletteImmediate(latest);
            }

            UpdateContentAndLayout();
            var targetLoc = ComputeTargetLocation();

            int slideOffset = S(14);
            Location = new Point(targetLoc.X, targetLoc.Y + slideOffset);
            Opacity = 0.0;

            if (!Visible)
                Show();

            ThemeManager.ApplyWindowChrome(Handle, _palette);
            DDCNative.SetForegroundWindow(Handle);
            Activate();

            int myToken = Interlocked.Increment(ref _entranceAnimToken);
            double elapsed = 0;
            const double duration = 0.19;

            _animator.Run(dt =>
            {
                if (myToken != Volatile.Read(ref _entranceAnimToken) || !Visible)
                    return false;

                elapsed += dt;
                float rawT = (float)Math.Clamp(elapsed / duration, 0.0, 1.0);
                float eased = 1f - MathF.Pow(1f - rawT, 3f);

                int y = targetLoc.Y + (int)Math.Round(slideOffset * (1f - eased));
                Location = new Point(targetLoc.X, y);
                Opacity = eased;

                return rawT < 1f;
            });
        }

        private Point ComputeTargetLocation()
        {
            var screen = Screen.FromPoint(Cursor.Position);
            var work = screen.WorkingArea;
            int margin = S(12);

            int x = work.Right - Width - margin;
            int y = work.Bottom - Height - margin;

            x = Math.Clamp(x, work.Left + margin, Math.Max(work.Left + margin, work.Right - Width - margin));
            y = Math.Clamp(y, work.Top + margin, Math.Max(work.Top + margin, work.Bottom - Height - margin));
            return new Point(x, y);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            TacticalGraphics.PrepareHighQuality(e.Graphics);

            // Top ROG segmented slash accent bar
            int barH = S(3);
            int seg1W = Width / 3;
            int seg2W = S(42);
            using (var accentBrush = new SolidBrush(_palette.AccentGlow))
            {
                e.Graphics.FillRectangle(accentBrush, 0, 0, seg1W, barH);
            }
            using (var powerBrush = new SolidBrush(_palette.PowerBadge))
            {
                var skewPts = new PointF[]
                {
                    new(seg1W + S(5), 0),
                    new(seg1W + S(5) + seg2W, 0),
                    new(seg1W + S(2) + seg2W, barH),
                    new(seg1W + S(2), barH)
                };
                e.Graphics.FillPolygon(powerBrush, skewPts);
            }
            using (var slashPen = new Pen(_palette.SlashStripe, S(2)))
            {
                int startX = seg1W + seg2W + S(12);
                for (int x = startX; x < Width; x += S(10))
                {
                    e.Graphics.DrawLine(slashPen, x + S(3), 0, x, barH);
                }
            }

            // Header brand text painted directly on form graphics (never clips at any High-DPI scale).
            int outerPad = S(16);
            int headerY = S(12);
            int headerH = S(26);
            string brand = "MoniVCP";
            var brandSize = TextRenderer.MeasureText(e.Graphics, brand, _fontTitle, Size.Empty, TextFormatFlags.NoPadding);
            var brandRect = new Rectangle(outerPad, headerY, brandSize.Width + S(8), headerH);
            TextRenderer.DrawText(
                e.Graphics, brand, _fontTitle, brandRect, _palette.Text,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

            var slashRect = new Rectangle(outerPad + brandSize.Width + S(8), headerY + S(1), S(32), headerH);
            TextRenderer.DrawText(
                e.Graphics, "///", _fontMonoBold, slashRect, _palette.AccentGlow,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

            // Footer status text painted directly
            int footerH = S(24);
            int footerY = ClientSize.Height - S(12) - footerH;
            int rightButtonsWidth = _settingsButton.Width + _logButton.Width + _exitButton.Width + S(24);
            string footerText = $"{BuildFooterMonitorText()} · HK×{_hotkeyHints.Count}";
            var footerRect = new Rectangle(outerPad + S(2), footerY, Math.Max(0, ClientSize.Width - outerPad * 2 - rightButtonsWidth), footerH);
            TextRenderer.DrawText(
                e.Graphics, footerText, _fontMono, footerRect, _palette.Muted,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

            using var borderPen = new Pen(_palette.Border, 1f);
            e.Graphics.DrawRectangle(borderPen, 0, 0, Width - 1, Height - 1);
        }

        private void ToggleSettingsView(bool open)
        {
            if (_isSettingsOpen == open)
                return;

            CancelKeyRecording();
            _isSettingsOpen = open;
            _settingsButton.Active = open;
            _settingsButton.Invalidate();

            UpdateContentAndLayout();

            if (Visible)
            {
                Location = ComputeTargetLocation();
            }
        }

        private void UpdateContentAndLayout()
        {
            SuspendLayout();
            _monitorPanel.SuspendLayout();
            _monitorScrollHost.SuspendLayout();
            _inputPanel.SuspendLayout();
            _settingsPanel.SuspendLayout();
            try
            {
                int cardW = S(480);
                int outerPad = S(16);
                int innerPad = S(12);
                int sectionGap = S(10);
                int contentW = cardW - outerPad * 2;

                // 1. Header right side: status badge + D1-D6 swatches
                int headerY = S(14);
                var (inputs, statusKind, statusText) = ResolveInputSources();
                _statusBadge.Text = statusText;
                _statusBadge.Tag = statusKind;
                UpdateStatusBadgeColors();

                int badgeW = TextRenderer.MeasureText(statusText, _fontMonoBold, Size.Empty, TextFormatFlags.NoPadding).Width + S(18);
                int badgeH = S(22);
                _statusBadge.Bounds = new Rectangle(cardW - outerPad - badgeW, headerY, badgeW, badgeH);

                int swSize = S(20);
                int swGap = S(4);
                int swX = _statusBadge.Left - S(10) - (_themeSwatches.Count * swSize + (_themeSwatches.Count - 1) * swGap);
                for (int i = 0; i < _themeSwatches.Count; i++)
                {
                    _themeSwatches[i].Bounds = new Rectangle(swX + i * (swSize + swGap), headerY + S(1), swSize, swSize);
                }

                int cursorY = S(48);

                _monitorPanel.Visible = !_isSettingsOpen;
                _powerCard.Visible = !_isSettingsOpen;
                _inputPanel.Visible = !_isSettingsOpen;
                _settingsPanel.Visible = _isSettingsOpen;

                if (_isSettingsOpen)
                {
                    cursorY = LayoutSettingsPanel(outerPad, innerPad, contentW, cursorY) + sectionGap;
                }
                else
                {
                    // 2. Top Asymmetric Bento Row (Left: Monitor List | Right: Clean Power Card)
                    int bentoGap = S(10);
                    int leftW = (int)Math.Round(contentW * 0.67) - bentoGap / 2;
                    int rightW = contentW - leftW - bentoGap;

                    RebuildMonitorRows();
                    _monitorPanel.HeaderLeftText = $"目標螢幕（{_monitors.Count} 台）";
                    _monitorPanel.HeaderHeight = S(32);

                    int totalRows = _monitorRows.Count;
                    int visibleRows = Math.Min(4, Math.Max(2, totalRows));
                    bool needsScroll = totalRows > 4;

                    int rowH = totalRows <= 2 ? S(46) : S(36);
                    int rowGap = totalRows <= 2 ? S(8) : S(6);

                    int hostY = S(36);
                    int hostW = leftW - innerPad * 2;
                    int hostH = visibleRows * rowH + (visibleRows - 1) * rowGap;
                    int rowContentW = needsScroll ? hostW - SystemInformation.VerticalScrollBarWidth - S(2) : hostW;

                    _monitorScrollHost.Bounds = new Rectangle(innerPad, hostY, hostW, hostH);
                    _monitorScrollHost.AutoScroll = needsScroll;

                    for (int i = 0; i < _monitorRows.Count; i++)
                    {
                        _monitorRows[i].Bounds = new Rectangle(0, i * (rowH + rowGap), rowContentW, rowH);
                    }

                    int topRowH = Math.Max(S(156), hostY + hostH + S(12));
                    _monitorPanel.Bounds = new Rectangle(outerPad, cursorY, leftW, topRowH);
                    _powerCard.Bounds = new Rectangle(outerPad + leftW + bentoGap, cursorY, rightW, topRowH);
                    cursorY += topRowH + sectionGap;

                    // 3. Input Sources Bento Panel (Fixed 2x3 min = 6 slots, expands up to 2x6+)
                    int minSlots = 6;
                    int totalSlots = Math.Max(minSlots, (int)Math.Ceiling(inputs.Count / 2.0) * 2);
                    int emptySlots = totalSlots - inputs.Count;

                    _inputPanel.HeaderLeftText = $"輸入來源 · {inputs.Count}/{totalSlots}";
                    _inputPanel.HeaderHeight = S(34);

                    int refW = S(96);
                    int refH = S(26);
                    _refreshButton.Bounds = new Rectangle(contentW - innerPad - refW, S(8), refW, refH);

                    RebuildInputGrid(inputs, emptySlots);

                    int gridTop = S(42);
                    int cols = 2;
                    int tileGap = S(8);
                    int tileW = (contentW - innerPad * 2 - tileGap) / cols;
                    int tileH = S(50);

                    for (int i = 0; i < _inputTiles.Count; i++)
                    {
                        int r = i / cols;
                        int c = i % cols;
                        _inputTiles[i].Bounds = new Rectangle(
                            innerPad + c * (tileW + tileGap),
                            gridTop + r * (tileH + tileGap),
                            tileW,
                            tileH);
                    }

                    for (int g = 0; g < _ghostSlots.Count; g++)
                    {
                        int idx = _inputTiles.Count + g;
                        int r = idx / cols;
                        int c = idx % cols;
                        _ghostSlots[g].Bounds = new Rectangle(
                            innerPad + c * (tileW + tileGap),
                            gridTop + r * (tileH + tileGap),
                            tileW,
                            tileH);
                    }

                    int rows = totalSlots / cols;
                    int inputPanelH = gridTop + rows * tileH + (rows - 1) * tileGap + S(12);
                    _inputPanel.Bounds = new Rectangle(outerPad, cursorY, contentW, inputPanelH);
                    cursorY += inputPanelH + sectionGap;
                }

                // 4. Footer buttons
                int footerH = S(24);
                int exitW = S(60);
                int logW = S(78);
                int setW = S(62);

                _exitButton.Bounds = new Rectangle(cardW - outerPad - exitW, cursorY, exitW, footerH);
                _logButton.Bounds = new Rectangle(_exitButton.Left - S(6) - logW, cursorY, logW, footerH);
                _settingsButton.Bounds = new Rectangle(_logButton.Left - S(6) - setW, cursorY, setW, footerH);

                cursorY += footerH + S(12);
                ClientSize = new Size(cardW, cursorY);
            }
            finally
            {
                _settingsPanel.ResumeLayout(true);
                _inputPanel.ResumeLayout(true);
                _monitorScrollHost.ResumeLayout(true);
                _monitorPanel.ResumeLayout(true);
                ResumeLayout(true);
                Invalidate();
            }
        }

        private int LayoutSettingsPanel(int outerPad, int innerPad, int contentW, int topY)
        {
            _settingsPanel.HeaderHeight = S(34);
            int backW = S(66);
            int backH = S(26);
            _settingsBackButton.Bounds = new Rectangle(contentW - innerPad - backW, S(8), backW, backH);

            int y = S(46);

            // Per-slot hotkey section header + Reset button
            int resetW = S(86);
            int resetH = S(24);
            _resetHotkeysButton.Bounds = new Rectangle(contentW - innerPad - resetW, y - S(2), resetW, resetH);
            y += S(28);

            // 2x3 per-slot combo recorder grid
            int slotCols = 2;
            int slotGap = S(8);
            int slotW = (contentW - innerPad * 2 - slotGap) / slotCols;
            int slotH = S(46);

            for (int i = 0; i < _keySlotButtons.Count; i++)
            {
                int r = i / slotCols;
                int c = i % slotCols;
                _keySlotButtons[i].Bounds = new Rectangle(
                    innerPad + c * (slotW + slotGap),
                    y + r * (slotH + slotGap),
                    slotW,
                    slotH);
            }

            int slotRows = (int)Math.Ceiling(_keySlotButtons.Count / (double)slotCols);
            y += slotRows * slotH + (slotRows - 1) * slotGap + S(32); // space for helper hint caption

            // Logging toggle
            y += S(20);
            int toggleH = S(42);
            _loggingToggle.Bounds = new Rectangle(innerPad, y, contentW - innerPad * 2, toggleH);
            y += toggleH + S(14);

            _settingsPanel.Bounds = new Rectangle(outerPad, topY, contentW, y);
            return topY + y;
        }

        private void SettingsPanel_PaintSectionLabels(object? sender, PaintEventArgs e)
        {
            TacticalGraphics.PrepareHighQuality(e.Graphics);
            int innerPad = S(12);

            if (_keySlotButtons.Count > 0)
            {
                var r1 = new Rectangle(innerPad, _keySlotButtons[0].Top - S(25), _settingsPanel.Width - innerPad * 2 - S(94), S(18));
                TextRenderer.DrawText(
                    e.Graphics, "功能快捷鍵（左鍵錄製 · 右鍵清除）", _fontSection, r1, _palette.Muted,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

                var lastSlot = _keySlotButtons[^1];
                var rHint = new Rectangle(innerPad, lastSlot.Bottom + S(6), _settingsPanel.Width - innerPad * 2, S(18));
                TextRenderer.DrawText(
                    e.Graphics, "支援任意左右 Ctrl·Alt·Shift（Esc 取消）",
                    _fontMono, rHint, Color.FromArgb(190, _palette.Muted),
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            }

            var r3 = new Rectangle(innerPad, _loggingToggle.Top - S(20), _settingsPanel.Width - innerPad * 2, S(18));
            TextRenderer.DrawText(
                e.Graphics, "系統日誌（settings.json 已整合快取）", _fontSection, r3, _palette.Muted,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }

        private string GetSlotKeyDisplay(int slotIndex)
        {
            var combo = slotIndex == 0
                ? _hotkeySettings.Power
                : _hotkeySettings.Inputs[slotIndex - 1];
            return HotkeyService.FormatCombo(combo);
        }

        private void KeySlotButton_Click(object? sender, EventArgs e)
        {
            if (sender is not TacticalKeySlotButton btn)
                return;

            if (_recordingSlotIndex == btn.SlotIndex)
            {
                CancelKeyRecording();
                return;
            }

            CancelKeyRecording();
            _recordingSlotIndex = btn.SlotIndex;
            btn.PreviewText = "修飾鍵+按鍵...";
            btn.Recording = true;

            SlotRecordingRequested?.Invoke(_recordingSlotIndex, true);
        }

        private void KeySlotButton_ClearRequested(object? sender, EventArgs e)
        {
            if (sender is not TacticalKeySlotButton btn)
                return;

            if (_recordingSlotIndex == btn.SlotIndex)
                CancelKeyRecording();

            AssignComboToSlot(btn.SlotIndex, HotkeyCombo.Empty());
        }

        private void CancelKeyRecording()
        {
            if (_recordingSlotIndex < 0)
                return;

            int prev = _recordingSlotIndex;
            _recordingSlotIndex = -1;
            foreach (var b in _keySlotButtons) b.Recording = false;
            SlotRecordingRequested?.Invoke(prev, false);
        }

        private void ResetHotkeysButton_Click(object? sender, EventArgs e)
        {
            CancelKeyRecording();
            _hotkeySettings = HotkeySettings.CreateDefault();
            RefreshKeySlotDisplays();
            HotkeySettingsChanged?.Invoke(_hotkeySettings.Clone());
        }

        private void LoggingToggle_Click(object? sender, EventArgs e)
        {
            _enableLogging = !_enableLogging;
            _loggingToggle.Checked = _enableLogging;
            LoggingToggled?.Invoke(_enableLogging);
        }

        private void AssignComboToSlot(int slotIndex, HotkeyCombo newCombo)
        {
            // Clear any conflicting slot so a single combo never triggers ambiguous actions.
            if (!newCombo.IsEmpty)
            {
                if (slotIndex != 0 && _hotkeySettings.Power.ConflictsWith(newCombo))
                    _hotkeySettings.Power = HotkeyCombo.Empty();

                for (int i = 0; i < _hotkeySettings.Inputs.Count; i++)
                {
                    if (i + 1 != slotIndex && _hotkeySettings.Inputs[i].ConflictsWith(newCombo))
                        _hotkeySettings.Inputs[i] = HotkeyCombo.Empty();
                }
            }

            if (slotIndex == 0)
                _hotkeySettings.Power = newCombo.Clone();
            else
                _hotkeySettings.Inputs[slotIndex - 1] = newCombo.Clone();

            RefreshKeySlotDisplays();
            HotkeySettingsChanged?.Invoke(_hotkeySettings.Clone());
        }

        private string BuildFooterMonitorText()
        {
            if (_selectedDevicePath == null)
                return $"ALL ({_monitors.Count})";

            var selected = _monitors.FirstOrDefault(m =>
                string.Equals(m.DevicePath, _selectedDevicePath, StringComparison.OrdinalIgnoreCase));
            return selected != null ? selected.DisplayName : "DISCONNECTED";
        }

        private void RebuildMonitorRows()
        {
            foreach (var old in _monitorRows)
            {
                old.Click -= MonitorRow_Click;
                _monitorScrollHost.Controls.Remove(old);
                old.Dispose();
            }
            _monitorRows.Clear();

            foreach (var monitor in _monitors)
            {
                var row = new TacticalMonitorRow
                {
                    Text = $"[{monitor.DisplayIndex}] {monitor.DisplayName}",
                    Tag = monitor.DevicePath,
                    IconKind = TacticalIconKind.Monitor,
                    IsPrimaryBadge = monitor.IsPrimary,
                    Selected = string.Equals(_selectedDevicePath, monitor.DevicePath, StringComparison.OrdinalIgnoreCase),
                    SharedFont = _fontBodyBold,
                    BadgeFont = _fontMonoBold
                };
                row.AttachAnimator(_animator);
                row.ApplyTheme(_palette);
                row.Click += MonitorRow_Click;
                _monitorRows.Add(row);
                _monitorScrollHost.Controls.Add(row);
            }

            var allRow = new TacticalMonitorRow
            {
                Text = "全部螢幕",
                Tag = null,
                IconKind = TacticalIconKind.AllMonitors,
                IsPrimaryBadge = false,
                Selected = _selectedDevicePath == null,
                SharedFont = _fontBodyBold,
                BadgeFont = _fontMonoBold
            };
            allRow.AttachAnimator(_animator);
            allRow.ApplyTheme(_palette);
            allRow.Click += MonitorRow_Click;
            _monitorRows.Add(allRow);
            _monitorScrollHost.Controls.Add(allRow);
        }

        private void RebuildInputGrid(IReadOnlyList<uint> inputs, int emptySlotCount)
        {
            foreach (var old in _inputTiles)
            {
                old.Click -= InputTile_Click;
                _inputPanel.Controls.Remove(old);
                old.Dispose();
            }
            _inputTiles.Clear();

            foreach (var oldSlot in _ghostSlots)
            {
                _inputPanel.Controls.Remove(oldSlot);
                oldSlot.Dispose();
            }
            _ghostSlots.Clear();

            foreach (uint code in inputs)
            {
                string hk = _hotkeyHints.TryGetValue(code, out var hint) ? hint : string.Empty;
                var tile = new TacticalInputTile
                {
                    InputCode = code,
                    IconKind = TacticalGraphics.GetIconForInputCode(code),
                    Text = DDC.GetInputSourceName(code),
                    HotkeyHint = hk,
                    IsActive = _activeInputCode == code,
                    TitleFont = _fontBodyBold,
                    MonoFont = _fontMono
                };
                tile.AttachAnimator(_animator);
                tile.ApplyTheme(_palette);
                tile.Click += InputTile_Click;
                _inputTiles.Add(tile);
                _inputPanel.Controls.Add(tile);
            }

            for (int i = 0; i < emptySlotCount; i++)
            {
                int slotNum = inputs.Count + i + 1;
                var slot = new TacticalGhostSlot
                {
                    SlotLabel = $"SLOT // {slotNum:00}",
                    MonoFont = _fontMono
                };
                slot.ApplyTheme(_palette);
                _ghostSlots.Add(slot);
                _inputPanel.Controls.Add(slot);
            }
        }

        private enum StatusKind { Detected, Cached, Pending, Default }

        private (IReadOnlyList<uint> Inputs, StatusKind Kind, string StatusText) ResolveInputSources()
        {
            if (_isRefreshing)
                return (ResolveRawInputsOnly(), StatusKind.Pending, "SCANNING...");

            if (_selectedDevicePath == null)
            {
                var union = new List<uint>();
                var seen = new HashSet<uint>();
                bool anyPending = false;
                bool anyCached = false;

                foreach (var m in _monitors)
                {
                    if (!m.CapabilitiesQueried) anyPending = true;
                    if (m.CapabilitiesFromCache) anyCached = true;
                    if (m.SupportedInputs != null)
                    {
                        foreach (uint code in m.SupportedInputs)
                            if (seen.Add(code)) union.Add(code);
                    }
                }

                if (union.Count > 0)
                    return anyCached
                        ? (union, StatusKind.Cached, "DDC // CACHE")
                        : (union, StatusKind.Detected, "DDC // LIVE");

                return anyPending
                    ? (DDC.DefaultInputSources, StatusKind.Pending, "SCANNING...")
                    : (DDC.DefaultInputSources, StatusKind.Default, "DEFAULT");
            }

            var selected = _monitors.FirstOrDefault(m =>
                string.Equals(m.DevicePath, _selectedDevicePath, StringComparison.OrdinalIgnoreCase));

            if (selected != null)
            {
                if (selected.SupportedInputs is { Count: > 0 })
                {
                    return selected.CapabilitiesFromCache
                        ? (selected.SupportedInputs, StatusKind.Cached, "DDC // CACHE")
                        : (selected.SupportedInputs, StatusKind.Detected, "DDC // LIVE");
                }

                return !selected.CapabilitiesQueried
                    ? (DDC.DefaultInputSources, StatusKind.Pending, "SCANNING...")
                    : (DDC.DefaultInputSources, StatusKind.Default, "DEFAULT");
            }

            return (DDC.DefaultInputSources, StatusKind.Default, "DEFAULT");
        }

        private IReadOnlyList<uint> ResolveRawInputsOnly()
        {
            if (_selectedDevicePath == null)
            {
                var union = _monitors
                    .Where(m => m.SupportedInputs != null)
                    .SelectMany(m => m.SupportedInputs!)
                    .Distinct()
                    .ToList();
                return union.Count > 0 ? union : DDC.DefaultInputSources;
            }

            var selected = _monitors.FirstOrDefault(m =>
                string.Equals(m.DevicePath, _selectedDevicePath, StringComparison.OrdinalIgnoreCase));
            return selected?.SupportedInputs is { Count: > 0 }
                ? selected.SupportedInputs
                : DDC.DefaultInputSources;
        }

        private void UpdateStatusBadgeColors()
        {
            var kind = _statusBadge.Tag is StatusKind k ? k : StatusKind.Default;
            switch (kind)
            {
                case StatusKind.Detected:
                case StatusKind.Cached:
                    _statusBadge.FillColor = _palette.OkBg;
                    _statusBadge.TextColor = _palette.OkText;
                    break;
                case StatusKind.Pending:
                    _statusBadge.FillColor = _palette.AccentSoft;
                    _statusBadge.TextColor = _palette.AccentSoftText;
                    break;
                default:
                    _statusBadge.FillColor = _palette.Tile;
                    _statusBadge.TextColor = _palette.Muted;
                    break;
            }
            _statusBadge.Invalidate();
        }

        private void ThemeSwatch_Click(object? sender, EventArgs e)
        {
            if (sender is TacticalThemeSwatch swatch && swatch.PresetId != _activePresetId)
            {
                _activePresetId = swatch.PresetId;
                foreach (var sw in _themeSwatches)
                    sw.Selected = sw.PresetId == _activePresetId;

                var targetPalette = ThemeManager.GetPalette(_activePresetId);
                AnimateThemeTo(targetPalette);
                ThemePresetChanged?.Invoke(_activePresetId);
            }
        }

        private void MonitorRow_Click(object? sender, EventArgs e)
        {
            if (sender is TacticalMonitorRow row)
            {
                string? newPath = row.Tag as string;
                _selectedDevicePath = newPath;
                MonitorSelected?.Invoke(newPath);
            }
        }

        private void InputTile_Click(object? sender, EventArgs e)
        {
            if (sender is TacticalInputTile tile)
            {
                _activeInputCode = tile.InputCode;
                foreach (var t in _inputTiles)
                {
                    t.IsActive = t.InputCode == _activeInputCode;
                    if (t.IsActive) t.TriggerPulse();
                }

                InputSelected?.Invoke(tile.InputCode);
            }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            // When recording, the low-level keyboard hook handles Esc/Backspace/Delete/combos cleanly.
            if (_recordingSlotIndex >= 0)
            {
                e.Handled = true;
                e.SuppressKeyPress = true;
                return;
            }

            if (e.KeyCode == Keys.Escape)
            {
                if (_isSettingsOpen) ToggleSettingsView(false);
                else Hide();
                e.Handled = true;
                return;
            }

            base.OnKeyDown(e);
        }

        protected override void OnDeactivate(EventArgs e)
        {
            base.OnDeactivate(e);
            CancelKeyRecording();
            _lastDeactivatedTick = Environment.TickCount64;
            Hide();
        }

        protected override void OnDpiChanged(DpiChangedEventArgs e)
        {
            base.OnDpiChanged(e);
            RebuildFonts();
            ApplyFontReferences();
            ApplyPaletteImmediate(_palette);
            UpdateContentAndLayout();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                CancelKeyRecording();
                _animator.Dispose();

                foreach (var sw in _themeSwatches) sw.Click -= ThemeSwatch_Click;
                _themeSwatches.Clear();

                foreach (var slot in _keySlotButtons)
                {
                    slot.Click -= KeySlotButton_Click;
                    slot.ClearRequested -= KeySlotButton_ClearRequested;
                }
                _keySlotButtons.Clear();

                foreach (var row in _monitorRows) row.Click -= MonitorRow_Click;
                _monitorRows.Clear();

                foreach (var tile in _inputTiles) tile.Click -= InputTile_Click;
                _inputTiles.Clear();

                _ghostSlots.Clear();
                _settingsPanel.Paint -= SettingsPanel_PaintSectionLabels;
                components?.Dispose();

                _fontTitle.Dispose();
                _fontSection.Dispose();
                _fontBodyBold.Dispose();
                _fontMono.Dispose();
                _fontMonoBold.Dispose();
            }

            base.Dispose(disposing);
        }
    }
}
