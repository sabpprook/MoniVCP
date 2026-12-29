using System.Diagnostics;
using System.Runtime.InteropServices;
using NHotkey;
using NHotkey.WindowsForms;

namespace MoniVCP
{
    internal sealed record HotkeySlotBinding(string Name, HotkeyCombo Combo, Func<Task> Action);

    /// <summary>
    /// Hybrid per-slot global hotkey service:
    /// - Uses NHotkey 4.0 (RegisterHotKey) for generic Ctrl / Alt / Shift / Ctrl+Alt / Ctrl+Shift / Shift+Alt bindings.
    /// - Uses a lightweight WH_KEYBOARD_LL hook for side-specific modifiers (LCtrl/RCtrl/LAlt/RAlt/LShift/RShift)
    ///   and for live keyboard combo recording.
    /// </summary>
    internal sealed class HotkeyService : IDisposable
    {
        private readonly object _sync = new();
        private readonly DDCNative.LowLevelKeyboardProc _hookProc;
        private readonly HashSet<int> _pressedVks = new();
        private readonly List<string> _registeredNHotkeys = new();
        private Dictionary<int, List<HotkeySlotBinding>> _hookBindings = new();

        private IntPtr _hookHandle;
        private IReadOnlyList<HotkeySlotBinding> _currentBindings = Array.Empty<HotkeySlotBinding>();
        private bool _isRecording;
        private bool _disposed;

        // Live recorder state (guarded by _sync)
        private Control? _recordHost;
        private Action<string>? _onRecordPreview;
        private Action<HotkeyCombo?, bool>? _onRecordCompleted;
        private string _lastPreview = string.Empty;

        private bool _recLCtrl;
        private bool _recRCtrl;
        private bool _recLAlt;
        private bool _recRAlt;
        private bool _recLShift;
        private bool _recRShift;
        private bool _recWin;

        public HotkeyService()
        {
            _hookProc = HookCallback;
        }

        public static bool IsSideSpecific(HotkeyModifier mod) => mod is
            HotkeyModifier.LCtrl or HotkeyModifier.RCtrl or
            HotkeyModifier.LAlt or HotkeyModifier.RAlt or
            HotkeyModifier.LShift or HotkeyModifier.RShift;

        public static string FormatModifier(HotkeyModifier mod) => mod switch
        {
            HotkeyModifier.Ctrl => "Ctrl",
            HotkeyModifier.Alt => "Alt",
            HotkeyModifier.Shift => "Shift",
            HotkeyModifier.LCtrl => "LCtrl",
            HotkeyModifier.RCtrl => "RCtrl",
            HotkeyModifier.LAlt => "LAlt",
            HotkeyModifier.RAlt => "RAlt",
            HotkeyModifier.LShift => "LShift",
            HotkeyModifier.RShift => "RShift",
            HotkeyModifier.CtrlAlt => "Ctrl+Alt",
            HotkeyModifier.CtrlShift => "Ctrl+Shift",
            HotkeyModifier.ShiftAlt => "Shift+Alt",
            _ => string.Empty
        };

        public static string FormatKeyName(Keys key) => key switch
        {
            Keys.None => string.Empty,
            Keys.Escape => "Esc",
            Keys.Return => "Enter",
            Keys.Back => "Backspace",
            Keys.Prior => "PgUp",
            Keys.Next => "PgDn",
            Keys.Capital => "Caps",
            Keys.Oemtilde => "`",
            Keys.OemMinus => "-",
            Keys.Oemplus => "=",
            Keys.OemOpenBrackets => "[",
            Keys.OemCloseBrackets => "]",
            Keys.OemPipe => "\\",
            Keys.OemSemicolon => ";",
            Keys.OemQuotes => "'",
            Keys.Oemcomma => ",",
            Keys.OemPeriod => ".",
            Keys.OemQuestion => "/",
            >= Keys.D0 and <= Keys.D9 => ((char)('0' + (key - Keys.D0))).ToString(),
            >= Keys.NumPad0 and <= Keys.NumPad9 => $"Num{key - Keys.NumPad0}",
            _ => key.ToString()
        };

        public static string FormatCombo(HotkeyCombo? combo)
        {
            if (combo == null || combo.IsEmpty)
                return string.Empty;

            return $"{FormatModifier(combo.Modifier)}+{FormatKeyName(combo.Key)}";
        }

        public IReadOnlySet<string> ApplyBindings(IReadOnlyList<HotkeySlotBinding> bindings)
        {
            var succeeded = new HashSet<string>(StringComparer.Ordinal);
            if (_disposed)
                return succeeded;

            bool recording;
            lock (_sync)
            {
                _currentBindings = bindings;
                recording = _isRecording;
            }

            ClearActiveRegistrations(keepHookIfRecording: recording);

            if (recording || bindings.Count == 0)
                return succeeded;

            var hookMap = new Dictionary<int, List<HotkeySlotBinding>>();

            foreach (var binding in bindings)
            {
                if (binding.Combo.IsEmpty)
                    continue;

                if (IsSideSpecific(binding.Combo.Modifier))
                {
                    int vk = (int)(binding.Combo.Key & Keys.KeyCode);
                    if (vk != 0)
                    {
                        if (!hookMap.TryGetValue(vk, out var list))
                        {
                            list = new List<HotkeySlotBinding>();
                            hookMap[vk] = list;
                        }
                        list.Add(binding);
                        succeeded.Add(binding.Name);
                    }
                    continue;
                }

                Keys modFlags = binding.Combo.Modifier switch
                {
                    HotkeyModifier.Ctrl => Keys.Control,
                    HotkeyModifier.Alt => Keys.Alt,
                    HotkeyModifier.Shift => Keys.Shift,
                    HotkeyModifier.CtrlAlt => Keys.Control | Keys.Alt,
                    HotkeyModifier.CtrlShift => Keys.Control | Keys.Shift,
                    HotkeyModifier.ShiftAlt => Keys.Shift | Keys.Alt,
                    _ => Keys.None
                };

                if (modFlags == Keys.None)
                    continue;

                try
                {
                    HotkeyManager.Current.AddOrReplace(binding.Name, modFlags | binding.Combo.Key, (s, e) =>
                    {
                        e.Handled = true;
                        _ = RunActionSafelyAsync(binding.Action, binding.Name);
                    });
                    lock (_sync)
                    {
                        _registeredNHotkeys.Add(binding.Name);
                    }
                    succeeded.Add(binding.Name);
                }
                catch (HotkeyAlreadyRegisteredException ex)
                {
                    Logger.Log($"Hotkey '{binding.Name}' ({FormatCombo(binding.Combo)}) already registered: {ex.Message}");
                }
                catch (Exception ex)
                {
                    Logger.LogError($"RegisterHotkey({binding.Name})", ex);
                }
            }

            lock (_sync)
            {
                _hookBindings = hookMap;
                _pressedVks.Clear();
                if (_hookBindings.Count > 0 || _isRecording)
                {
                    EnsureHookInstalledLocked();
                }
                else
                {
                    UninstallHookLocked();
                }
            }

            return succeeded;
        }

        public void StartRecording(
            Control uiHost,
            Action<string> onLivePreview,
            Action<HotkeyCombo?, bool> onCompleted)
        {
            if (_disposed)
                return;

            ClearActiveRegistrations(keepHookIfRecording: true);

            lock (_sync)
            {
                _recordHost = uiHost;
                _onRecordPreview = onLivePreview;
                _onRecordCompleted = onCompleted;
                _isRecording = true;

                // Seed initial modifier state from current hardware keys.
                _recLCtrl = IsDown(DDCNative.VK_LCONTROL);
                _recRCtrl = IsDown(DDCNative.VK_RCONTROL);
                _recLAlt = IsDown(DDCNative.VK_LMENU);
                _recRAlt = IsDown(DDCNative.VK_RMENU);
                _recLShift = IsDown(DDCNative.VK_LSHIFT);
                _recRShift = IsDown(DDCNative.VK_RSHIFT);
                _recWin = IsDown(DDCNative.VK_LWIN) || IsDown(DDCNative.VK_RWIN);
                _lastPreview = string.Empty;

                EnsureHookInstalledLocked();
            }

            EmitPreview(BuildRecordingPreviewText());
        }

        public void StopRecording()
        {
            bool wasRecording;
            IReadOnlyList<HotkeySlotBinding> bindings;
            lock (_sync)
            {
                wasRecording = _isRecording;
                _isRecording = false;
                _recordHost = null;
                _onRecordPreview = null;
                _onRecordCompleted = null;
                _lastPreview = string.Empty;
                bindings = _currentBindings;
            }

            if (wasRecording && !_disposed)
            {
                ApplyBindings(bindings);
            }
        }

        private void ClearActiveRegistrations(bool keepHookIfRecording)
        {
            List<string> toRemove;
            lock (_sync)
            {
                toRemove = new List<string>(_registeredNHotkeys);
                _registeredNHotkeys.Clear();
                _hookBindings.Clear();
                _pressedVks.Clear();

                if (!keepHookIfRecording && !_isRecording)
                {
                    UninstallHookLocked();
                }
            }

            foreach (string name in toRemove)
            {
                try { HotkeyManager.Current.Remove(name); } catch { }
            }
        }

        private void EnsureHookInstalledLocked()
        {
            if (_hookHandle != IntPtr.Zero)
                return;

            using var process = Process.GetCurrentProcess();
            using var module = process.MainModule;
            IntPtr hMod = DDCNative.GetModuleHandle(module?.ModuleName);
            _hookHandle = DDCNative.SetWindowsHookEx(DDCNative.WH_KEYBOARD_LL, _hookProc, hMod, 0);
            if (_hookHandle == IntPtr.Zero)
            {
                int err = Marshal.GetLastWin32Error();
                Logger.Log($"SetWindowsHookEx(WH_KEYBOARD_LL) failed. Win32Error=0x{err:X8}");
            }
        }

        private void UninstallHookLocked()
        {
            if (_hookHandle == IntPtr.Zero)
                return;

            DDCNative.UnhookWindowsHookEx(_hookHandle);
            _hookHandle = IntPtr.Zero;
        }

        private static bool IsDown(int vk) => (DDCNative.GetAsyncKeyState(vk) & 0x8000) != 0;

        private (HotkeyModifier Modifier, bool Valid, bool AnyHeld) ResolveRecordedModifierLocked()
        {
            bool ctrl = _recLCtrl || _recRCtrl;
            bool alt = _recLAlt || _recRAlt;
            bool shift = _recLShift || _recRShift;
            int families = (ctrl ? 1 : 0) + (alt ? 1 : 0) + (shift ? 1 : 0);

            if (_recWin || families >= 3)
                return (HotkeyModifier.None, false, true);

            if (families == 0)
                return (HotkeyModifier.None, false, false);

            if (families == 2)
            {
                if (ctrl && alt) return (HotkeyModifier.CtrlAlt, true, true);
                if (ctrl && shift) return (HotkeyModifier.CtrlShift, true, true);
                if (shift && alt) return (HotkeyModifier.ShiftAlt, true, true);
                return (HotkeyModifier.None, false, true);
            }

            // Single modifier family: preserve exact Left vs Right side!
            if (_recLCtrl && _recRCtrl) return (HotkeyModifier.Ctrl, true, true);
            if (_recLCtrl) return (HotkeyModifier.LCtrl, true, true);
            if (_recRCtrl) return (HotkeyModifier.RCtrl, true, true);

            if (_recLAlt && _recRAlt) return (HotkeyModifier.Alt, true, true);
            if (_recLAlt) return (HotkeyModifier.LAlt, true, true);
            if (_recRAlt) return (HotkeyModifier.RAlt, true, true);

            if (_recLShift && _recRShift) return (HotkeyModifier.Shift, true, true);
            if (_recLShift) return (HotkeyModifier.LShift, true, true);
            return (HotkeyModifier.RShift, true, true);
        }

        private string BuildRecordingPreviewText()
        {
            lock (_sync)
            {
                var (mod, valid, anyHeld) = ResolveRecordedModifierLocked();
                if (!anyHeld)
                    return "修飾鍵+按鍵...";
                if (!valid)
                    return "僅支援 L/R 或雙修飾鍵";
                return $"{FormatModifier(mod)} + ...";
            }
        }

        private void EmitPreview(string text)
        {
            Control? host;
            Action<string>? cb;
            lock (_sync)
            {
                if (!_isRecording || text == _lastPreview)
                    return;
                _lastPreview = text;
                host = _recordHost;
                cb = _onRecordPreview;
            }

            if (host != null && cb != null && !host.IsDisposed && host.IsHandleCreated)
            {
                try { host.BeginInvoke(new Action(() => cb(text))); } catch { }
            }
        }

        private void CompleteRecording(HotkeyCombo? combo, bool cancelled)
        {
            Control? host;
            Action<HotkeyCombo?, bool>? cb;
            lock (_sync)
            {
                if (!_isRecording)
                    return;
                _isRecording = false;
                host = _recordHost;
                cb = _onRecordCompleted;
                _recordHost = null;
                _onRecordPreview = null;
                _onRecordCompleted = null;
                _lastPreview = string.Empty;
            }

            if (host != null && cb != null && !host.IsDisposed && host.IsHandleCreated)
            {
                try
                {
                    host.BeginInvoke(new Action(() =>
                    {
                        cb(combo, cancelled);
                        // Ensure bindings are synced even if callback didn't modify anything (e.g., cancelled).
                        ApplyBindings(_currentBindings);
                    }));
                }
                catch { }
            }
            else
            {
                ApplyBindings(_currentBindings);
            }
        }

        private bool UpdateRecordedModifierFlagLocked(int vkCode, bool isDown)
        {
            switch (vkCode)
            {
                case DDCNative.VK_LCONTROL: _recLCtrl = isDown; return true;
                case DDCNative.VK_RCONTROL: _recRCtrl = isDown; return true;
                case DDCNative.VK_LMENU: _recLAlt = isDown; return true;
                case DDCNative.VK_RMENU: _recRAlt = isDown; return true;
                case DDCNative.VK_LSHIFT: _recLShift = isDown; return true;
                case DDCNative.VK_RSHIFT: _recRShift = isDown; return true;
                case DDCNative.VK_LWIN:
                case DDCNative.VK_RWIN:
                    _recWin = isDown;
                    return true;
                case DDCNative.VK_CONTROL:
                    _recLCtrl = isDown;
                    return true;
                case DDCNative.VK_MENU:
                    _recLAlt = isDown;
                    return true;
                case DDCNative.VK_SHIFT:
                    _recLShift = isDown;
                    return true;
                default:
                    return false;
            }
        }

        private static bool MatchesSideModifier(HotkeyModifier mod)
        {
            bool lCtrl = IsDown(DDCNative.VK_LCONTROL);
            bool rCtrl = IsDown(DDCNative.VK_RCONTROL);
            bool lAlt = IsDown(DDCNative.VK_LMENU);
            bool rAlt = IsDown(DDCNative.VK_RMENU);
            bool lShift = IsDown(DDCNative.VK_LSHIFT);
            bool rShift = IsDown(DDCNative.VK_RSHIFT);
            bool win = IsDown(DDCNative.VK_LWIN) || IsDown(DDCNative.VK_RWIN);

            if (win)
                return false;

            return mod switch
            {
                HotkeyModifier.LCtrl => lCtrl && !rCtrl && !lAlt && !rAlt && !lShift && !rShift,
                HotkeyModifier.RCtrl => rCtrl && !lCtrl && !lAlt && !rAlt && !lShift && !rShift,
                HotkeyModifier.LAlt => lAlt && !rAlt && !lCtrl && !rCtrl && !lShift && !rShift,
                HotkeyModifier.RAlt => rAlt && !lAlt && !lCtrl && !rCtrl && !lShift && !rShift,
                HotkeyModifier.LShift => lShift && !rShift && !lCtrl && !rCtrl && !lAlt && !rAlt,
                HotkeyModifier.RShift => rShift && !lShift && !lCtrl && !rCtrl && !lAlt && !rAlt,
                _ => false
            };
        }

        private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0)
            {
                int msg = (int)wParam;
                bool isDown = msg == DDCNative.WM_KEYDOWN || msg == DDCNative.WM_SYSKEYDOWN;
                bool isUp = msg == DDCNative.WM_KEYUP || msg == DDCNative.WM_SYSKEYUP;

                if (isDown || isUp)
                {
                    int vkCode = Marshal.ReadInt32(lParam);

                    bool recording;
                    lock (_sync) { recording = _isRecording; }

                    if (recording)
                    {
                        bool isMod;
                        lock (_sync)
                        {
                            isMod = UpdateRecordedModifierFlagLocked(vkCode, isDown);
                        }

                        if (isMod)
                        {
                            EmitPreview(BuildRecordingPreviewText());
                            // Always pass modifier key events through so Windows never gets stuck modifier state.
                            return DDCNative.CallNextHookEx(_hookHandle, nCode, wParam, lParam);
                        }

                        // Ignore non-modifier key-up events during recording.
                        if (isUp)
                        {
                            return (IntPtr)1;
                        }

                        // Non-modifier key pressed!
                        HotkeyModifier resolvedMod;
                        bool valid;
                        bool anyHeld;
                        lock (_sync)
                        {
                            (resolvedMod, valid, anyHeld) = ResolveRecordedModifierLocked();
                        }

                        var key = (Keys)vkCode;
                        if (!anyHeld)
                        {
                            if (key == Keys.Escape)
                            {
                                CompleteRecording(null, cancelled: true);
                                return (IntPtr)1;
                            }
                            if (key is Keys.Back or Keys.Delete)
                            {
                                CompleteRecording(HotkeyCombo.Empty(), cancelled: false);
                                return (IntPtr)1;
                            }

                            EmitPreview("請先按住修飾鍵!");
                            return (IntPtr)1;
                        }

                        if (!valid)
                        {
                            EmitPreview("僅支援 L/R 或雙修飾鍵");
                            return (IntPtr)1;
                        }

                        CompleteRecording(new HotkeyCombo { Modifier = resolvedMod, Key = key }, cancelled: false);
                        return (IntPtr)1;
                    }

                    // Normal side-specific global hotkey matching
                    if (isUp)
                    {
                        lock (_sync) { _pressedVks.Remove(vkCode); }
                    }
                    else
                    {
                        HotkeySlotBinding? matched = null;
                        bool suppress = false;

                        lock (_sync)
                        {
                            if (_hookBindings.TryGetValue(vkCode, out var candidates))
                            {
                                foreach (var candidate in candidates)
                                {
                                    if (MatchesSideModifier(candidate.Combo.Modifier))
                                    {
                                        suppress = true;
                                        if (_pressedVks.Add(vkCode))
                                            matched = candidate;
                                        break;
                                    }
                                }
                            }
                        }

                        if (matched != null)
                        {
                            var action = matched.Action;
                            var name = matched.Name;
                            Task.Run(() => RunActionSafelyAsync(action, name));
                        }

                        if (suppress)
                            return (IntPtr)1;
                    }
                }
            }

            return DDCNative.CallNextHookEx(_hookHandle, nCode, wParam, lParam);
        }

        private static async Task RunActionSafelyAsync(Func<Task> action, string name)
        {
            try
            {
                Logger.Log($"Running DDC action: {name}");
                await action().ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                Logger.LogError($"Action({name})", ex);
            }
        }

        public void Dispose()
        {
            if (_disposed)
                return;

            _disposed = true;
            lock (_sync)
            {
                _isRecording = false;
                _recordHost = null;
                _onRecordPreview = null;
                _onRecordCompleted = null;
            }
            ClearActiveRegistrations(keepHookIfRecording: false);
        }
    }
}
