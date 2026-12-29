using System.Runtime.InteropServices;
using System.Text;

namespace MoniVCP
{
    internal static class DDC
    {
        private const int CommandDelayMs = 50;
        private const int MaxRetries = 2;
        private const uint MaxPhysicalMonitorsPerHandle = 16;

        #region Models & Enums

        private enum Command : byte
        {
            InputSelect = 0x60,
            PowerMode = 0xD6
        }

        public enum InputSource : uint
        {
            VGA_1 = 0x01,
            VGA_2 = 0x02,
            DVI_1 = 0x03,
            DVI_2 = 0x04,
            DP_1 = 0x0F,
            DP_2 = 0x10,
            HDMI_1 = 0x11,
            HDMI_2 = 0x12,
            HDMI_3 = 0x13,
            HDMI_4 = 0x14,
            USB_C_1 = 0x19,
            USB_C_2 = 0x1A,
            USB_C_DP_Alt = 0x1B,
            USB_C_DP_Alt_2 = 0x1C,
        }

        public enum PowerMode : byte
        {
            On = 0x01,
            Standby = 0x02,
            Suspend = 0x03,
            Off = 0x04,
            OffButton = 0x05,
        }

        private static readonly PowerMode[] PowerOffPriority =
        {
            PowerMode.OffButton,
            PowerMode.Off,
            PowerMode.Suspend,
            PowerMode.Standby
        };

        public static readonly IReadOnlyList<uint> DefaultInputSources = new uint[]
        {
            (uint)InputSource.DP_1,
            (uint)InputSource.DP_2,
            (uint)InputSource.HDMI_1,
            (uint)InputSource.HDMI_2,
            (uint)InputSource.USB_C_1,
            (uint)InputSource.VGA_1,
            (uint)InputSource.DVI_1,
        };

        public sealed class MonitorInfo
        {
            public string DevicePath { get; init; } = string.Empty;
            public string GdiDeviceName { get; init; } = string.Empty;
            public string EdidName { get; init; } = string.Empty;
            public string? DdcModel { get; set; }
            public bool IsPrimary { get; init; }
            public int DisplayIndex { get; init; }
            public IReadOnlyList<uint>? SupportedInputs { get; set; }
            public IReadOnlyList<PowerMode>? SupportedPowerModes { get; set; }
            public string? RawCapabilities { get; set; }
            public bool CapabilitiesQueried { get; set; }
            public bool CapabilitiesFromCache { get; set; }

            public string DisplayName
            {
                get
                {
                    bool hasEdid = !string.IsNullOrWhiteSpace(EdidName) && !IsGenericMonitorName(EdidName);
                    bool hasDdc = !string.IsNullOrWhiteSpace(DdcModel) && !IsGenericMonitorName(DdcModel);

                    if (hasEdid && hasDdc)
                    {
                        if (EdidName.Contains(DdcModel!, StringComparison.OrdinalIgnoreCase))
                            return EdidName;
                        if (DdcModel!.Contains(EdidName, StringComparison.OrdinalIgnoreCase))
                            return DdcModel!;
                        return $"{EdidName} ({DdcModel})";
                    }

                    if (hasEdid)
                        return EdidName;
                    if (hasDdc)
                        return DdcModel!;

                    return !string.IsNullOrWhiteSpace(GdiDeviceName)
                        ? GdiDeviceName
                        : $"Monitor {DisplayIndex}";
                }
            }
        }

        private sealed record EdidTargetInfo(string FriendlyName, string DevicePath);

        private sealed record EnumeratedDisplay(
            IntPtr HMonitor,
            string GdiDeviceName,
            string DevicePath,
            string EdidName,
            bool IsPrimary);

        #endregion

        private static readonly SemaphoreSlim _ddcLock = new(1, 1);

        #region Public API

        public static string GetInputSourceName(uint code)
        {
            return code switch
            {
                (uint)InputSource.VGA_1 => "VGA 1",
                (uint)InputSource.VGA_2 => "VGA 2",
                (uint)InputSource.DVI_1 => "DVI 1",
                (uint)InputSource.DVI_2 => "DVI 2",
                (uint)InputSource.DP_1 => "DisplayPort 1",
                (uint)InputSource.DP_2 => "DisplayPort 2",
                (uint)InputSource.HDMI_1 => "HDMI 1",
                (uint)InputSource.HDMI_2 => "HDMI 2",
                (uint)InputSource.HDMI_3 => "HDMI 3",
                (uint)InputSource.HDMI_4 => "HDMI 4",
                (uint)InputSource.USB_C_1 => "USB-C / Type-C",
                (uint)InputSource.USB_C_2 => "USB-C / Type-C 2",
                (uint)InputSource.USB_C_DP_Alt => "USB-C (DP Alt)",
                (uint)InputSource.USB_C_DP_Alt_2 => "USB-C 2 (DP Alt)",
                _ => $"Input 0x{code:X2}"
            };
        }

        /// <summary>
        /// Fast, non-blocking monitor discovery using QueryDisplayConfig (EDID) + persistent raw DDC capability cache.
        /// Does not touch the I2C/DDC bus so it is safe to call on the UI thread.
        /// </summary>
        public static List<MonitorInfo> GetMonitors()
        {
            var displays = EnumerateDisplays();
            var ordered = displays
                .OrderByDescending(d => d.IsPrimary)
                .ThenBy(d => d.GdiDeviceName, StringComparer.OrdinalIgnoreCase)
                .ToList();

            var result = new List<MonitorInfo>(ordered.Count);
            for (int i = 0; i < ordered.Count; i++)
            {
                var d = ordered[i];
                var info = new MonitorInfo
                {
                    DevicePath = d.DevicePath,
                    GdiDeviceName = d.GdiDeviceName,
                    EdidName = d.EdidName,
                    IsPrimary = d.IsPrimary,
                    DisplayIndex = i + 1,
                };

                if (CapabilitiesCache.TryGet(d.DevicePath, out var cached))
                {
                    if (cached.Parsed != null)
                    {
                        info.DdcModel = cached.Parsed.DdcModel;
                        info.SupportedInputs = cached.Parsed.SupportedInputs.Count > 0 ? cached.Parsed.SupportedInputs : null;
                        info.SupportedPowerModes = cached.Parsed.SupportedPowerModes.Count > 0 ? cached.Parsed.SupportedPowerModes : null;
                        info.RawCapabilities = cached.RawCapabilities;
                    }

                    // If we have a valid cached entry from disk (or we already queried this session), don't block startup with I2C.
                    info.CapabilitiesQueried = cached.Succeeded || cached.QueriedThisSession;
                    info.CapabilitiesFromCache = cached.Succeeded && cached.FromDiskCache;
                }

                result.Add(info);
            }

            return result;
        }

        /// <summary>
        /// Queries DDC/CI capabilities strings in the background and persists raw responses to cache.
        /// </summary>
        public static async Task<bool> QueryCapabilitiesAsync(string? targetDevicePath = null, bool forceRefresh = false)
        {
            await _ddcLock.WaitAsync().ConfigureAwait(false);
            try
            {
                Logger.Log($"QueryCapabilitiesAsync start: target={targetDevicePath ?? "ALL"}, force={forceRefresh}");
                return await Task.Run(() => QueryCapabilitiesCore(targetDevicePath, forceRefresh)).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                Logger.LogError("QueryCapabilitiesAsync", ex);
                return false;
            }
            finally
            {
                _ddcLock.Release();
            }
        }

        /// <summary>
        /// Sends VCP 0x60 (Input Select) to the specified monitor DevicePath, or all monitors when null.
        /// </summary>
        public static async Task SetInputSelectAsync(string? targetDevicePath, uint inputCode)
        {
            await _ddcLock.WaitAsync().ConfigureAwait(false);
            try
            {
                Logger.Log($"SetInputSelectAsync start: 0x{inputCode:X2} ({GetInputSourceName(inputCode)}) -> target={targetDevicePath ?? "ALL"}");
                await Task.Run(() =>
                {
                    ExecuteOnPhysicalMonitors(targetDevicePath, (display, hPhysical) =>
                    {
                        bool ok = ExecuteWithRetry(
                            () => DDCNative.SetVCPFeature(hPhysical, (byte)Command.InputSelect, inputCode),
                            $"SetInputSelect(0x{inputCode:X2}) on {display.EdidName}");

                        Logger.Log($"SetInputSelect 0x{inputCode:X2} ({GetInputSourceName(inputCode)}) -> {display.GdiDeviceName} [{display.EdidName}]: {(ok ? "OK" : "FAILED")}");
                    });
                }).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                Logger.LogError($"SetInputSelectAsync(0x{inputCode:X2})", ex);
            }
            finally
            {
                _ddcLock.Release();
            }
        }

        public static Task SetInputSelectAsync(string? targetDevicePath, InputSource source)
            => SetInputSelectAsync(targetDevicePath, (uint)source);

        /// <summary>
        /// Toggles VCP 0xD6 (Power Mode) using the target monitor's reported capability modes.
        /// </summary>
        public static async Task PowerOnOffAsync(string? targetDevicePath)
        {
            await _ddcLock.WaitAsync().ConfigureAwait(false);
            try
            {
                Logger.Log($"PowerOnOffAsync start -> target={targetDevicePath ?? "ALL"}");
                await Task.Run(() =>
                {
                    ExecuteOnPhysicalMonitors(targetDevicePath, (display, hPhysical) =>
                    {
                        uint currentRaw = 0;
                        bool readOk = ExecuteWithRetry(
                            () => DDCNative.GetVCPFeatureAndVCPFeatureReply(hPhysical, (byte)Command.PowerMode, IntPtr.Zero, out currentRaw, out _),
                            $"GetPowerMode on {display.EdidName}");

                        // MCCS requires at least 40-50ms between consecutive DDC/CI commands.
                        Thread.Sleep(CommandDelayMs);

                        var (offMode, supportedSummary) = ResolvePowerOffMode(display.DevicePath);
                        PowerMode targetMode;

                        if (readOk)
                        {
                            var currentMode = (PowerMode)(currentRaw & 0xFF);
                            targetMode = currentMode != PowerMode.On ? PowerMode.On : offMode;
                            Logger.Log($"PowerOnOff read={currentMode} (raw=0x{currentRaw:X}), supported=[{supportedSummary}] -> target={targetMode} (0x{(byte)targetMode:X2}) on {display.GdiDeviceName} [{display.EdidName}]");
                        }
                        else
                        {
                            // If monitor is powered off/asleep and fails to answer GetVCP, attempt to wake it.
                            targetMode = PowerMode.On;
                            Logger.Log($"PowerOnOff read failed, supported=[{supportedSummary}] -> attempting wake ({targetMode}) on {display.GdiDeviceName} [{display.EdidName}]");
                        }

                        bool writeOk = ExecuteWithRetry(
                            () => DDCNative.SetVCPFeature(hPhysical, (byte)Command.PowerMode, (uint)targetMode),
                            $"SetPowerMode({targetMode}) on {display.EdidName}");

                        Logger.Log($"PowerOnOff write {targetMode} -> {display.GdiDeviceName}: {(writeOk ? "OK" : "FAILED")}");
                    });
                }).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                Logger.LogError("PowerOnOffAsync", ex);
            }
            finally
            {
                _ddcLock.Release();
            }
        }

        #endregion

        #region Display Enumeration & EDID (QueryDisplayConfig)

        private static List<EnumeratedDisplay> EnumerateDisplays()
        {
            var edidMap = QueryEdidDisplayNames();
            var hMonitors = new List<IntPtr>();

            DDCNative.MonitorEnumProc callback = (hMonitor, hdc, rect, data) =>
            {
                if (hMonitor != IntPtr.Zero)
                    hMonitors.Add(hMonitor);
                return true;
            };

            if (!DDCNative.EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, callback, IntPtr.Zero))
            {
                Logger.Log($"EnumDisplayMonitors failed. Win32Error={Marshal.GetLastWin32Error()}");
                return new List<EnumeratedDisplay>();
            }

            var displays = new List<EnumeratedDisplay>(hMonitors.Count);
            foreach (var hMonitor in hMonitors)
            {
                var mi = new DDCNative.MONITORINFOEX { cbSize = (uint)Marshal.SizeOf<DDCNative.MONITORINFOEX>() };
                if (!DDCNative.GetMonitorInfo(hMonitor, ref mi))
                {
                    Logger.Log($"GetMonitorInfo failed for 0x{hMonitor:X}. Win32Error={Marshal.GetLastWin32Error()}");
                    continue;
                }

                string gdiName = mi.szDevice ?? string.Empty;
                bool isPrimary = (mi.dwFlags & DDCNative.MONITORINFOF_PRIMARY) != 0;

                string edidName = string.Empty;
                string devicePath = gdiName;

                if (!string.IsNullOrEmpty(gdiName) && edidMap.TryGetValue(gdiName, out var edidInfo))
                {
                    edidName = edidInfo.FriendlyName;
                    if (!string.IsNullOrWhiteSpace(edidInfo.DevicePath))
                        devicePath = edidInfo.DevicePath;
                }

                displays.Add(new EnumeratedDisplay(hMonitor, gdiName, devicePath, edidName, isPrimary));
            }

            return displays;
        }

        private static Dictionary<string, EdidTargetInfo> QueryEdidDisplayNames()
        {
            var map = new Dictionary<string, EdidTargetInfo>(StringComparer.OrdinalIgnoreCase);

            for (int attempt = 0; attempt < 3; attempt++)
            {
                int err = DDCNative.GetDisplayConfigBufferSizes(DDCNative.QDC_ONLY_ACTIVE_PATHS, out uint pathCount, out uint modeCount);
                if (err != DDCNative.ERROR_SUCCESS || pathCount == 0)
                {
                    Logger.Log($"GetDisplayConfigBufferSizes returned {err}, paths={pathCount}");
                    return map;
                }

                var paths = new DDCNative.DISPLAYCONFIG_PATH_INFO[pathCount];
                var modes = new DDCNative.DISPLAYCONFIG_MODE_INFO[modeCount];

                err = DDCNative.QueryDisplayConfig(DDCNative.QDC_ONLY_ACTIVE_PATHS, ref pathCount, paths, ref modeCount, modes, IntPtr.Zero);
                if (err == DDCNative.ERROR_INSUFFICIENT_BUFFER)
                    continue;

                if (err != DDCNative.ERROR_SUCCESS)
                {
                    Logger.Log($"QueryDisplayConfig returned {err}");
                    return map;
                }

                for (int i = 0; i < pathCount; i++)
                {
                    var path = paths[i];

                    var sourceName = new DDCNative.DISPLAYCONFIG_SOURCE_DEVICE_NAME
                    {
                        header = new DDCNative.DISPLAYCONFIG_DEVICE_INFO_HEADER
                        {
                            type = DDCNative.DISPLAYCONFIG_DEVICE_INFO_GET_SOURCE_NAME,
                            size = (uint)Marshal.SizeOf<DDCNative.DISPLAYCONFIG_SOURCE_DEVICE_NAME>(),
                            adapterId = path.sourceInfo.adapterId,
                            id = path.sourceInfo.id
                        }
                    };

                    if (DDCNative.DisplayConfigGetDeviceInfo(ref sourceName) != DDCNative.ERROR_SUCCESS)
                        continue;

                    string gdiName = sourceName.viewGdiDeviceName?.Trim() ?? string.Empty;
                    if (string.IsNullOrEmpty(gdiName))
                        continue;

                    var targetName = new DDCNative.DISPLAYCONFIG_TARGET_DEVICE_NAME
                    {
                        header = new DDCNative.DISPLAYCONFIG_DEVICE_INFO_HEADER
                        {
                            type = DDCNative.DISPLAYCONFIG_DEVICE_INFO_GET_TARGET_NAME,
                            size = (uint)Marshal.SizeOf<DDCNative.DISPLAYCONFIG_TARGET_DEVICE_NAME>(),
                            adapterId = path.targetInfo.adapterId,
                            id = path.targetInfo.id
                        }
                    };

                    if (DDCNative.DisplayConfigGetDeviceInfo(ref targetName) != DDCNative.ERROR_SUCCESS)
                        continue;

                    string friendly = targetName.monitorFriendlyDeviceName?.Trim() ?? string.Empty;
                    string devPath = targetName.monitorDevicePath?.Trim() ?? string.Empty;

                    if (!map.ContainsKey(gdiName))
                    {
                        map[gdiName] = new EdidTargetInfo(friendly, devPath);
                    }
                }

                break;
            }

            return map;
        }

        #endregion

        #region Safe Physical Monitor Execution & Capabilities

        private static (PowerMode OffMode, string SupportedSummary) ResolvePowerOffMode(string devicePath)
        {
            if (CapabilitiesCache.TryGet(devicePath, out var entry) &&
                entry.Parsed?.SupportedPowerModes is { Count: > 0 } supported)
            {
                string summary = string.Join(", ", supported.Select(m => $"{m}(0x{(byte)m:X2})"));
                foreach (var candidate in PowerOffPriority)
                {
                    if (supported.Contains(candidate))
                        return (candidate, summary);
                }

                return (PowerMode.OffButton, summary);
            }

            return (PowerMode.OffButton, "unknown");
        }

        private static void ExecuteOnPhysicalMonitors(string? targetDevicePath, Action<EnumeratedDisplay, IntPtr> action)
        {
            var displays = EnumerateDisplays();
            if (displays.Count == 0)
            {
                Logger.Log("ExecuteOnPhysicalMonitors: EnumerateDisplays returned 0 displays.");
                return;
            }

            int matchedCount = 0;
            foreach (var display in displays)
            {
                if (targetDevicePath != null &&
                    !string.Equals(display.DevicePath, targetDevicePath, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                matchedCount++;

                uint num = 0;
                if (!DDCNative.GetNumberOfPhysicalMonitorsFromHMONITOR(display.HMonitor, out num))
                {
                    Logger.Log($"GetNumberOfPhysicalMonitorsFromHMONITOR failed for {display.GdiDeviceName} (0x{display.HMonitor:X}). Win32Error=0x{Marshal.GetLastWin32Error():X8}");
                    continue;
                }

                if (num == 0 || num > MaxPhysicalMonitorsPerHandle)
                {
                    Logger.Log($"Invalid physical monitor count ({num}) for {display.GdiDeviceName}. Skipping.");
                    continue;
                }

                var monitors = new DDCNative.PHYSICAL_MONITOR[num];
                if (!DDCNative.GetPhysicalMonitorsFromHMONITOR(display.HMonitor, num, monitors))
                {
                    Logger.Log($"GetPhysicalMonitorsFromHMONITOR failed for {display.GdiDeviceName}. Win32Error=0x{Marshal.GetLastWin32Error():X8}");
                    continue;
                }

                try
                {
                    foreach (var pm in monitors)
                    {
                        // dxva2.dll returns 0-based physical monitor handles; IntPtr.Zero is a valid handle for the first monitor.
                        if (pm.hPhysicalMonitor == DDCNative.INVALID_HANDLE_VALUE)
                        {
                            Logger.Log($"ExecuteOnPhysicalMonitors: skipping invalid physical monitor handle (-1) for {display.GdiDeviceName}.");
                            continue;
                        }

                        action(display, pm.hPhysicalMonitor);
                        Thread.Sleep(CommandDelayMs);
                    }
                }
                finally
                {
                    if (!DDCNative.DestroyPhysicalMonitors(num, monitors))
                    {
                        Logger.Log($"DestroyPhysicalMonitors failed for {display.GdiDeviceName}. Win32Error=0x{Marshal.GetLastWin32Error():X8}");
                    }
                }
            }

            if (matchedCount == 0)
            {
                Logger.Log($"ExecuteOnPhysicalMonitors: no display matched targetDevicePath='{targetDevicePath}'.");
            }
        }

        private static bool QueryCapabilitiesCore(string? targetDevicePath, bool forceRefresh)
        {
            if (forceRefresh)
            {
                CapabilitiesCache.Invalidate(targetDevicePath);
            }

            bool updated = false;

            ExecuteOnPhysicalMonitors(targetDevicePath, (display, hPhysical) =>
            {
                if (!forceRefresh &&
                    CapabilitiesCache.TryGet(display.DevicePath, out var existing) &&
                    existing.Succeeded)
                {
                    return;
                }

                string? caps = ReadCapabilitiesString(hPhysical, display.EdidName);
                if (!string.IsNullOrWhiteSpace(caps))
                {
                    var parsed = CapabilitiesParser.Parse(caps);
                    CapabilitiesCache.SaveSuccess(display.DevicePath, display.EdidName, caps, parsed);

#if DEBUG
                    Logger.Log($"Raw capabilities [{display.GdiDeviceName}]: {caps}");
#else
                    if (parsed.SupportedInputs.Count == 0 && parsed.SupportedPowerModes.Count == 0)
                    {
                        Logger.Log($"Raw capabilities [{display.GdiDeviceName}]: {caps}");
                    }
#endif

                    string inputsSummary = parsed.SupportedInputs.Count > 0
                        ? string.Join(", ", parsed.SupportedInputs.Select(c => $"0x{c:X2}({GetInputSourceName(c)})"))
                        : "none";
                    string powerSummary = parsed.SupportedPowerModes.Count > 0
                        ? string.Join(", ", parsed.SupportedPowerModes.Select(m => $"0x{(byte)m:X2}({m})"))
                        : "none";

                    Logger.Log($"Capabilities OK [{display.GdiDeviceName} / EDID='{display.EdidName}'] -> model='{parsed.DdcModel ?? ""}', mccs='{parsed.MccsVersion ?? ""}', inputs=[{inputsSummary}], powerModes=[{powerSummary}]");
                    updated = true;
                }
                else
                {
                    CapabilitiesCache.MarkFailure(display.DevicePath);
                    Logger.Log($"Capabilities unavailable [{display.GdiDeviceName} / EDID='{display.EdidName}']");
                }
            });

            return updated;
        }

        private static string? ReadCapabilitiesString(IntPtr hPhysical, string monitorLabel)
        {
            for (int attempt = 0; attempt <= MaxRetries; attempt++)
            {
                uint length = 0;
                if (!DDCNative.GetCapabilitiesStringLength(hPhysical, out length) || length == 0 || length > 65536)
                {
                    int err = Marshal.GetLastWin32Error();
                    Logger.Log($"GetCapabilitiesStringLength failed on {monitorLabel} (attempt {attempt + 1}): len={length}, err=0x{err:X8}");
                    Thread.Sleep(CommandDelayMs * (attempt + 1));
                    continue;
                }

                var buffer = new byte[length];
                if (DDCNative.CapabilitiesRequestAndCapabilitiesReply(hPhysical, buffer, length))
                {
                    int nullIndex = Array.IndexOf(buffer, (byte)0);
                    int count = nullIndex >= 0 ? nullIndex : buffer.Length;
                    return Encoding.ASCII.GetString(buffer, 0, count).Trim();
                }

                int replyErr = Marshal.GetLastWin32Error();
                Logger.Log($"CapabilitiesRequestAndCapabilitiesReply failed on {monitorLabel} (attempt {attempt + 1}): err=0x{replyErr:X8}");
                Thread.Sleep(CommandDelayMs * (attempt + 1));
            }

            return null;
        }

        private static bool ExecuteWithRetry(Func<bool> operation, string operationName)
        {
            for (int attempt = 0; attempt <= MaxRetries; attempt++)
            {
                if (operation())
                    return true;

                int err = Marshal.GetLastWin32Error();
                Logger.Log($"{operationName} failed (attempt {attempt + 1}/{MaxRetries + 1}), Win32Error=0x{err:X8}");

                if (attempt < MaxRetries)
                    Thread.Sleep(CommandDelayMs * (attempt + 1));
            }

            return false;
        }

        private static bool IsGenericMonitorName(string? name)
        {
            if (string.IsNullOrWhiteSpace(name))
                return true;

            string trimmed = name.Trim();
            return trimmed.Equals("Generic PnP Monitor", StringComparison.OrdinalIgnoreCase) ||
                   trimmed.Equals("Generic Non-PnP Monitor", StringComparison.OrdinalIgnoreCase) ||
                   trimmed.Contains("一般 PnP", StringComparison.OrdinalIgnoreCase);
        }

        #endregion
    }
}
