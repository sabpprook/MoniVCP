using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace MoniVCP
{
    public partial class Form1 : Form
    {
        private readonly System.Windows.Forms.Timer _displayChangeDebounceTimer;
        private readonly ControlCardForm _controlCard;
        private readonly HotkeyService _hotkeyService;
        private readonly AppSettings _settings;
        private readonly uint _showCardMessage;
        private Icon? _trayIcon;

        private List<DDC.MonitorInfo> _monitors = new();
        private Dictionary<uint, string> _hotkeyHints = new();
        private string _powerHotkeyHint = "Shift+Esc";
        private string? _selectedDevicePath; // null = 全部螢幕
        private string _lastMonitorSignature = string.Empty;
        private string _lastHotkeySignature = string.Empty;
        private bool _initializedSelection;
        private bool _eventsSubscribed;
        private int _capabilitiesQueryInFlight;

        public Form1()
        {
            InitializeComponent();

            _settings = AppSettings.Current;
            Logger.IsEnabled = _settings.EnableLogging;

            _showCardMessage = DDCNative.RegisterWindowMessage(Program.ShowCardMessageName);
            _hotkeyService = new HotkeyService();

            _displayChangeDebounceTimer = new System.Windows.Forms.Timer(components!)
            {
                Interval = 800
            };
            _displayChangeDebounceTimer.Tick += DisplayChangeDebounceTimer_Tick;

            _controlCard = new ControlCardForm(_settings.ThemePreset, _settings.Hotkeys, _settings.EnableLogging);
            _controlCard.MonitorSelected += OnCardMonitorSelected;
            _controlCard.InputSelected += OnCardInputSelected;
            _controlCard.PowerRequested += OnCardPowerRequested;
            _controlCard.RefreshRequested += OnCardRefreshRequested;
            _controlCard.OpenLogRequested += OnCardOpenLogRequested;
            _controlCard.ExitRequested += OnCardExitRequested;
            _controlCard.ThemePresetChanged += OnCardThemePresetChanged;
            _controlCard.HotkeySettingsChanged += OnCardHotkeySettingsChanged;
            _controlCard.LoggingToggled += OnCardLoggingToggled;
            _controlCard.SlotRecordingRequested += OnCardSlotRecordingRequested;
        }

        private void Form1_Load(object? sender, EventArgs e)
        {
            _trayIcon = Properties.Resources.main;
            notifyIcon1.Icon = _trayIcon;
            notifyIcon1.Visible = true;
            Visible = false;

            SystemEvents.DisplaySettingsChanged += SystemEvents_DisplaySettingsChanged;
            SystemEvents.UserPreferenceChanged += SystemEvents_UserPreferenceChanged;
            _eventsSubscribed = true;

            RefreshMonitors(queryDdcInBackground: true, forceDdcRefresh: false);
            Logger.Log("Form1_Load completed; tray icon visible.");
        }

        protected override void WndProc(ref Message m)
        {
            if (_showCardMessage != 0 && (uint)m.Msg == _showCardMessage)
            {
                BeginInvoke(new Action(() =>
                {
                    RefreshMonitors(queryDdcInBackground: true, forceDdcRefresh: false);
                    _controlCard.ShowNearTray();
                }));
                return;
            }

            if (m.Msg == DDCNative.WM_DISPLAYCHANGE)
            {
                ScheduleDisplayRefresh();
            }
            else if (m.Msg == DDCNative.WM_SETTINGCHANGE)
            {
                string? param = m.LParam != IntPtr.Zero ? Marshal.PtrToStringUni(m.LParam) : null;
                if (string.Equals(param, "ImmersiveColorSet", StringComparison.OrdinalIgnoreCase))
                {
                    ApplySystemTheme();
                }
            }

            base.WndProc(ref m);
        }

        private void NotifyIcon1_MouseUp(object? sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left && e.Button != MouseButtons.Right)
                return;

            if (_controlCard.Visible || _controlCard.WasJustDismissed)
            {
                _controlCard.Hide();
                return;
            }

            RefreshMonitors(queryDdcInBackground: true, forceDdcRefresh: false);
            _controlCard.ShowNearTray();
        }

        private void ApplySystemTheme()
        {
            if (IsDisposed || !IsHandleCreated)
                return;

            try
            {
                _controlCard.SyncSystemTheme();
            }
            catch (Exception ex)
            {
                Logger.LogError("ApplySystemTheme", ex);
            }
        }

        /// <summary>
        /// Priority order: DisplayPort -> HDMI -> USB-C / DP Alt -> DVI -> VGA (max 5 dynamic hotkeys).
        /// </summary>
        private static int GetInputHotkeyPriority(uint code) => code switch
        {
            (uint)DDC.InputSource.DP_1 or (uint)DDC.InputSource.DP_2 => 1,
            (uint)DDC.InputSource.HDMI_1 or (uint)DDC.InputSource.HDMI_2 or
            (uint)DDC.InputSource.HDMI_3 or (uint)DDC.InputSource.HDMI_4 => 2,
            (uint)DDC.InputSource.USB_C_1 or (uint)DDC.InputSource.USB_C_2 or
            (uint)DDC.InputSource.USB_C_DP_Alt or (uint)DDC.InputSource.USB_C_DP_Alt_2 => 3,
            (uint)DDC.InputSource.DVI_1 or (uint)DDC.InputSource.DVI_2 => 4,
            (uint)DDC.InputSource.VGA_1 or (uint)DDC.InputSource.VGA_2 => 5,
            _ => 6
        };

        private IReadOnlyList<uint> ResolveInputsForCurrentSelection()
        {
            if (_selectedDevicePath == null)
            {
                var union = _monitors
                    .Where(m => m.SupportedInputs is { Count: > 0 })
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

        private void UpdateDynamicHotkeys(bool force = false)
        {
            var hkSettings = _settings.Hotkeys;
            var ranked = ResolveInputsForCurrentSelection()
                .Distinct()
                .OrderBy(GetInputHotkeyPriority)
                .ThenBy(code => code)
                .Take(AppSettings.MaxInputHotkeySlots)
                .ToList();

            string powerSig = HotkeyService.FormatCombo(hkSettings.Power);
            string inputsSig = string.Join(",", hkSettings.Inputs.Select(HotkeyService.FormatCombo));
            string signature = $"{powerSig}|{inputsSig}|{string.Join(",", ranked.Select(c => $"0x{c:X2}"))}";
            if (!force && string.Equals(signature, _lastHotkeySignature, StringComparison.Ordinal))
                return;

            _lastHotkeySignature = signature;

            var bindings = new List<HotkeySlotBinding>
            {
                new("PowerOnOff", hkSettings.Power.Clone(), () => DDC.PowerOnOffAsync(_selectedDevicePath))
            };

            var inputCodeByName = new Dictionary<string, (uint Code, HotkeyCombo Combo)>(StringComparer.Ordinal);
            for (int i = 0; i < ranked.Count; i++)
            {
                string name = $"DynInput_{i + 1}";
                uint code = ranked[i];
                var combo = hkSettings.Inputs[i].Clone();
                bindings.Add(new HotkeySlotBinding(name, combo, () => DDC.SetInputSelectAsync(_selectedDevicePath, code)));
                inputCodeByName[name] = (code, combo);
            }

            var bound = _hotkeyService.ApplyBindings(bindings);

            _powerHotkeyHint = bound.Contains("PowerOnOff")
                ? HotkeyService.FormatCombo(hkSettings.Power)
                : string.Empty;

            var hints = new Dictionary<uint, string>();
            foreach (var kv in inputCodeByName)
            {
                if (bound.Contains(kv.Key))
                {
                    hints[kv.Value.Code] = HotkeyService.FormatCombo(kv.Value.Combo);
                }
            }
            _hotkeyHints = hints;

            string mapSummary = hints.Count == 0
                ? "none"
                : string.Join(", ", ranked.Where(hints.ContainsKey).Select(c => $"{hints[c]}->{DDC.GetInputSourceName(c)}(0x{c:X2})"));
            Logger.Log($"Dynamic hotkeys bound: power='{_powerHotkeyHint}', inputs=[{mapSummary}]");
        }

        private void PushCardState()
        {
            _controlCard.UpdateState(
                _monitors,
                _selectedDevicePath,
                _powerHotkeyHint,
                _hotkeyHints,
                _settings.Hotkeys,
                _settings.EnableLogging);
        }

        private void SystemEvents_DisplaySettingsChanged(object? sender, EventArgs e)
        {
            if (IsDisposed || !IsHandleCreated)
                return;

            try { BeginInvoke(new Action(ScheduleDisplayRefresh)); } catch { }
        }

        private void SystemEvents_UserPreferenceChanged(object? sender, UserPreferenceChangedEventArgs e)
        {
            if (e.Category != UserPreferenceCategory.General &&
                e.Category != UserPreferenceCategory.Color &&
                e.Category != UserPreferenceCategory.VisualStyle)
            {
                return;
            }

            if (IsDisposed || !IsHandleCreated)
                return;

            try { BeginInvoke(new Action(ApplySystemTheme)); } catch { }
        }

        private void ScheduleDisplayRefresh()
        {
            _displayChangeDebounceTimer.Stop();
            _displayChangeDebounceTimer.Start();
        }

        private void DisplayChangeDebounceTimer_Tick(object? sender, EventArgs e)
        {
            _displayChangeDebounceTimer.Stop();
            Logger.Log("Display topology change detected; refreshing monitors.");
            RefreshMonitors(queryDdcInBackground: true, forceDdcRefresh: false);
        }

        private void RefreshMonitors(bool queryDdcInBackground, bool forceDdcRefresh)
        {
            _monitors = DDC.GetMonitors();

            if (!_initializedSelection)
            {
                _selectedDevicePath = _monitors.FirstOrDefault(m => m.IsPrimary)?.DevicePath
                    ?? _monitors.FirstOrDefault()?.DevicePath;
                _initializedSelection = true;
            }

            UpdateDynamicHotkeys();
            UpdateNotifyIconText();
            PushCardState();

            bool needsQuery = queryDdcInBackground && (forceDdcRefresh || _monitors.Any(m => !m.CapabilitiesQueried));
            string signature = string.Join("|", _monitors.Select(m => $"{m.DisplayIndex}:{m.DevicePath}:{m.DisplayName}:{m.IsPrimary}:{m.CapabilitiesFromCache}"));

            if (forceDdcRefresh || !string.Equals(signature, _lastMonitorSignature, StringComparison.Ordinal))
            {
                _lastMonitorSignature = signature;
                string summary = _monitors.Count == 0
                    ? "none"
                    : string.Join("; ", _monitors.Select(m => $"[{m.DisplayIndex}] {m.DisplayName} ({m.GdiDeviceName}, primary={m.IsPrimary}, cached={m.CapabilitiesFromCache})"));
                Logger.Log($"RefreshMonitors: count={_monitors.Count}, monitors=[{summary}], queryDdc={needsQuery}, force={forceDdcRefresh}");
            }

            if (needsQuery)
            {
                _ = QueryCapabilitiesInBackgroundAsync(forceDdcRefresh);
            }
        }

        private async Task QueryCapabilitiesInBackgroundAsync(bool forceRefresh)
        {
            if (Interlocked.CompareExchange(ref _capabilitiesQueryInFlight, 1, 0) != 0)
                return;

            if (!IsDisposed && IsHandleCreated)
            {
                BeginInvoke(new Action(() => _controlCard.SetRefreshing(true)));
            }

            try
            {
                bool updated = await DDC.QueryCapabilitiesAsync(null, forceRefresh).ConfigureAwait(false);
                if (!IsDisposed && IsHandleCreated)
                {
                    BeginInvoke(new Action(() =>
                    {
                        _controlCard.SetRefreshing(false);
                        if (updated)
                        {
                            _monitors = DDC.GetMonitors();
                            UpdateDynamicHotkeys();
                            UpdateNotifyIconText();
                            PushCardState();
                        }
                    }));
                }
            }
            catch (Exception ex)
            {
                Logger.LogError("QueryCapabilitiesInBackgroundAsync", ex);
                if (!IsDisposed && IsHandleCreated)
                {
                    BeginInvoke(new Action(() => _controlCard.SetRefreshing(false)));
                }
            }
            finally
            {
                Interlocked.Exchange(ref _capabilitiesQueryInFlight, 0);
            }
        }

        private void UpdateNotifyIconText()
        {
            string targetLabel;
            if (_selectedDevicePath == null)
            {
                targetLabel = "全部螢幕";
            }
            else
            {
                var selected = _monitors.FirstOrDefault(m =>
                    string.Equals(m.DevicePath, _selectedDevicePath, StringComparison.OrdinalIgnoreCase));
                targetLabel = selected != null ? selected.DisplayName : "未連線螢幕";
            }

            string fullText = $"MoniVCP - {targetLabel}";
            notifyIcon1.Text = fullText.Length <= 63 ? fullText : fullText.Substring(0, 60) + "...";
        }

        private void OnCardMonitorSelected(string? devicePath)
        {
            _selectedDevicePath = devicePath;
            UpdateDynamicHotkeys();
            UpdateNotifyIconText();
            PushCardState();
            Logger.Log($"Target monitor changed to: {_selectedDevicePath ?? "ALL"}");
        }

        private static async Task RunDdcActionAsync(Func<Task> action, string actionName)
        {
            try
            {
                Logger.Log($"Running DDC action: {actionName}");
                await action().ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                Logger.LogError($"Action({actionName})", ex);
            }
        }

        private void OnCardInputSelected(uint code)
        {
            _ = RunDdcActionAsync(
                () => DDC.SetInputSelectAsync(_selectedDevicePath, code),
                $"CardInput(0x{code:X2})");
        }

        private void OnCardPowerRequested()
        {
            _ = RunDdcActionAsync(
                () => DDC.PowerOnOffAsync(_selectedDevicePath),
                "CardPowerOnOff");
        }

        private void OnCardRefreshRequested()
        {
            RefreshMonitors(queryDdcInBackground: true, forceDdcRefresh: true);
        }

        private void OnCardThemePresetChanged(ThemePresetId presetId)
        {
            _settings.ThemePreset = presetId;
            AppSettings.Save(_settings);
            Logger.Log($"Theme preset switched to: {presetId}");
        }

        private void OnCardHotkeySettingsChanged(HotkeySettings newSettings)
        {
            _settings.Hotkeys = newSettings.Clone();
            _settings.Hotkeys.NormalizeAndMigrate();
            AppSettings.Save(_settings);

            UpdateDynamicHotkeys(force: true);
            PushCardState();
        }

        private void OnCardLoggingToggled(bool enabled)
        {
            _settings.EnableLogging = enabled;
            AppSettings.Save(_settings);
            Logger.IsEnabled = enabled;
            if (enabled)
                Logger.Log("Logging enabled by user.");
            PushCardState();
        }

        private void OnCardSlotRecordingRequested(int slotIndex, bool start)
        {
            if (!start)
            {
                _hotkeyService.StopRecording();
                return;
            }

            _hotkeyService.StartRecording(
                _controlCard,
                preview => _controlCard.UpdateRecordingPreview(preview),
                (combo, cancelled) => _controlCard.CompleteSlotRecording(combo, cancelled));
        }

        private void OnCardOpenLogRequested()
        {
            try
            {
                string logPath = Logger.LogFilePath;
                if (!File.Exists(logPath) && Logger.IsEnabled)
                {
                    Logger.Log("Log opened by user.");
                }

                if (!File.Exists(logPath))
                {
                    MessageBox.Show("目前尚未產生 DDC.log（若已停用日誌記錄，請先於「設定」開啟）。", "MoniVCP", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                Process.Start(new ProcessStartInfo
                {
                    FileName = logPath,
                    UseShellExecute = true
                });
            }
            catch (Exception ex)
            {
                Logger.LogError("OpenLog", ex);
            }
        }

        private void OnCardExitRequested()
        {
            _controlCard.Hide();
            Close();
            Application.Exit();
        }

        private void Form1_FormClosing(object? sender, FormClosingEventArgs e)
        {
            if (_eventsSubscribed)
            {
                SystemEvents.DisplaySettingsChanged -= SystemEvents_DisplaySettingsChanged;
                SystemEvents.UserPreferenceChanged -= SystemEvents_UserPreferenceChanged;
                _eventsSubscribed = false;
            }

            _displayChangeDebounceTimer.Stop();
            _displayChangeDebounceTimer.Tick -= DisplayChangeDebounceTimer_Tick;

            _hotkeyService.Dispose();

            _controlCard.MonitorSelected -= OnCardMonitorSelected;
            _controlCard.InputSelected -= OnCardInputSelected;
            _controlCard.PowerRequested -= OnCardPowerRequested;
            _controlCard.RefreshRequested -= OnCardRefreshRequested;
            _controlCard.OpenLogRequested -= OnCardOpenLogRequested;
            _controlCard.ExitRequested -= OnCardExitRequested;
            _controlCard.ThemePresetChanged -= OnCardThemePresetChanged;
            _controlCard.HotkeySettingsChanged -= OnCardHotkeySettingsChanged;
            _controlCard.LoggingToggled -= OnCardLoggingToggled;
            _controlCard.SlotRecordingRequested -= OnCardSlotRecordingRequested;
            _controlCard.Dispose();

            notifyIcon1.MouseUp -= NotifyIcon1_MouseUp;
            notifyIcon1.Visible = false;
            notifyIcon1.Icon = null;

            _trayIcon?.Dispose();
            _trayIcon = null;
        }
    }
}
