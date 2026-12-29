using System.Text.Json;
using System.Text.Json.Serialization;

namespace MoniVCP
{
    internal enum ThemePresetId
    {
        D1,
        D2,
        D3,
        D4,
        D5,
        D6
    }

    internal enum HotkeyModifier
    {
        None,
        Ctrl,
        Alt,
        Shift,
        LCtrl,
        RCtrl,
        LAlt,
        RAlt,
        LShift,
        RShift,
        CtrlAlt,
        CtrlShift,
        ShiftAlt
    }

    internal sealed class HotkeyCombo
    {
        [JsonConverter(typeof(JsonStringEnumConverter))]
        public HotkeyModifier Modifier { get; set; } = HotkeyModifier.None;

        [JsonConverter(typeof(JsonStringEnumConverter))]
        public Keys Key { get; set; } = Keys.None;

        [JsonIgnore]
        public bool IsEmpty => Modifier == HotkeyModifier.None || Key == Keys.None;

        public HotkeyCombo Clone() => new() { Modifier = Modifier, Key = Key };

        public static HotkeyCombo Empty() => new();

        public bool ConflictsWith(HotkeyCombo other)
        {
            if (IsEmpty || other.IsEmpty || Key != other.Key)
                return false;

            if (Modifier == other.Modifier)
                return true;

            // Generic modifier overlaps its left/right side-specific counterparts.
            return (Modifier, other.Modifier) switch
            {
                (HotkeyModifier.Ctrl, HotkeyModifier.LCtrl or HotkeyModifier.RCtrl) => true,
                (HotkeyModifier.LCtrl or HotkeyModifier.RCtrl, HotkeyModifier.Ctrl) => true,
                (HotkeyModifier.Alt, HotkeyModifier.LAlt or HotkeyModifier.RAlt) => true,
                (HotkeyModifier.LAlt or HotkeyModifier.RAlt, HotkeyModifier.Alt) => true,
                (HotkeyModifier.Shift, HotkeyModifier.LShift or HotkeyModifier.RShift) => true,
                (HotkeyModifier.LShift or HotkeyModifier.RShift, HotkeyModifier.Shift) => true,
                _ => false
            };
        }
    }

    internal sealed class HotkeySettings
    {
        public HotkeyCombo Power { get; set; } = new() { Modifier = HotkeyModifier.Shift, Key = Keys.Escape };

        public List<HotkeyCombo> Inputs { get; set; } = CreateDefaultInputCombos();

        // Optional legacy fields for seamless migration from the previous single-modifier schema.
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? Modifier { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? PowerKey { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<string>? InputKeys { get; set; }

        public static HotkeySettings CreateDefault() => new();

        public static List<HotkeyCombo> CreateDefaultInputCombos() => new()
        {
            new HotkeyCombo { Modifier = HotkeyModifier.Shift, Key = Keys.F1 },
            new HotkeyCombo { Modifier = HotkeyModifier.Shift, Key = Keys.F2 },
            new HotkeyCombo { Modifier = HotkeyModifier.Shift, Key = Keys.F3 },
            new HotkeyCombo { Modifier = HotkeyModifier.Shift, Key = Keys.F4 },
            new HotkeyCombo { Modifier = HotkeyModifier.Shift, Key = Keys.F5 }
        };

        public bool NormalizeAndMigrate()
        {
            bool migrated = false;

            if (!string.IsNullOrWhiteSpace(Modifier) || !string.IsNullOrWhiteSpace(PowerKey) || InputKeys != null)
            {
                migrated = true;
                var legacyMod = ParseLegacyModifier(Modifier);

                if (legacyMod != HotkeyModifier.None)
                {
                    if (Enum.TryParse<Keys>(PowerKey, true, out var pk) && pk != Keys.None)
                        Power = new HotkeyCombo { Modifier = legacyMod, Key = pk };

                    if (InputKeys is { Count: > 0 })
                    {
                        var migratedInputs = new List<HotkeyCombo>();
                        foreach (var raw in InputKeys)
                        {
                            if (Enum.TryParse<Keys>(raw, true, out var ik) && ik != Keys.None)
                                migratedInputs.Add(new HotkeyCombo { Modifier = legacyMod, Key = ik });
                            else
                                migratedInputs.Add(HotkeyCombo.Empty());
                        }
                        Inputs = migratedInputs;
                    }
                }
                else
                {
                    Power = HotkeyCombo.Empty();
                    Inputs = Enumerable.Range(0, AppSettings.MaxInputHotkeySlots)
                        .Select(_ => HotkeyCombo.Empty())
                        .ToList();
                }

                Modifier = null;
                PowerKey = null;
                InputKeys = null;
            }

            Power ??= new HotkeyCombo { Modifier = HotkeyModifier.Shift, Key = Keys.Escape };
            Inputs ??= new List<HotkeyCombo>();

            var defaults = CreateDefaultInputCombos();
            for (int i = Inputs.Count; i < AppSettings.MaxInputHotkeySlots; i++)
            {
                Inputs.Add(defaults[i]);
            }

            if (Inputs.Count > AppSettings.MaxInputHotkeySlots)
            {
                Inputs.RemoveRange(AppSettings.MaxInputHotkeySlots, Inputs.Count - AppSettings.MaxInputHotkeySlots);
            }

            for (int i = 0; i < Inputs.Count; i++)
            {
                Inputs[i] ??= HotkeyCombo.Empty();
            }

            return migrated;
        }

        private static HotkeyModifier ParseLegacyModifier(string? raw)
        {
            if (string.IsNullOrWhiteSpace(raw) || raw.Equals("Disabled", StringComparison.OrdinalIgnoreCase))
                return HotkeyModifier.None;

            return Enum.TryParse<HotkeyModifier>(raw, true, out var parsed)
                ? parsed
                : HotkeyModifier.Shift;
        }

        public HotkeySettings Clone() => new()
        {
            Power = Power.Clone(),
            Inputs = Inputs.Select(c => c.Clone()).ToList()
        };
    }

    internal sealed class PersistedCapabilityItem
    {
        public string DevicePath { get; set; } = string.Empty;
        public string EdidName { get; set; } = string.Empty;
        public string RawCapabilities { get; set; } = string.Empty;
        public DateTime UpdatedAtUtc { get; set; }
    }

    internal sealed class AppSettings
    {
        public const int MaxInputHotkeySlots = 5;

        [JsonConverter(typeof(JsonStringEnumConverter))]
        public ThemePresetId ThemePreset { get; set; } = ThemePresetId.D3;

        public bool EnableLogging { get; set; } = true;

        public HotkeySettings Hotkeys { get; set; } = new();

        public List<PersistedCapabilityItem> CapabilitiesCache { get; set; } = new();

        private static readonly object _sync = new();
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            WriteIndented = true
        };

        private static AppSettings? _current;

        public static AppSettings Current
        {
            get
            {
                lock (_sync)
                {
                    _current ??= LoadLocked();
                    return _current;
                }
            }
        }

        private static string GetPrimaryPath() => Path.Combine(AppContext.BaseDirectory, "settings.json");

        private static string GetFallbackDir()
        {
            string dir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "MoniVCP");
            Directory.CreateDirectory(dir);
            return dir;
        }

        private static string GetFallbackPath() => Path.Combine(GetFallbackDir(), "settings.json");

        public static AppSettings Load() => Current;

        private static AppSettings LoadLocked()
        {
            AppSettings settings;
            bool shouldSave = false;

            try
            {
                string path = GetPrimaryPath();
                if (!File.Exists(path))
                {
                    string fallback = GetFallbackPath();
                    path = File.Exists(fallback) ? fallback : path;
                }

                if (File.Exists(path))
                {
                    string json = File.ReadAllText(path);
                    settings = JsonSerializer.Deserialize<AppSettings>(json, JsonOptions) ?? new AppSettings();
                }
                else
                {
                    settings = new AppSettings();
                }
            }
            catch (Exception ex)
            {
                Logger.LogError("AppSettings.Load", ex);
                settings = new AppSettings();
            }

            settings.Hotkeys ??= new HotkeySettings();
            shouldSave |= settings.Hotkeys.NormalizeAndMigrate();
            settings.CapabilitiesCache ??= new List<PersistedCapabilityItem>();

            shouldSave |= MigrateLegacyCacheFile(settings, Path.Combine(AppContext.BaseDirectory, "capabilities_cache.json"));
            shouldSave |= MigrateLegacyCacheFile(
                settings,
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MoniVCP", "capabilities_cache.json"));

            if (shouldSave)
            {
                SaveInternalLocked(settings);
            }

            return settings;
        }

        private static bool MigrateLegacyCacheFile(AppSettings settings, string legacyPath)
        {
            try
            {
                if (!File.Exists(legacyPath))
                    return false;

                string json = File.ReadAllText(legacyPath);
                var legacyItems = JsonSerializer.Deserialize<List<PersistedCapabilityItem>>(json, JsonOptions);
                bool merged = false;

                if (legacyItems != null)
                {
                    foreach (var item in legacyItems)
                    {
                        if (string.IsNullOrWhiteSpace(item.DevicePath) || string.IsNullOrWhiteSpace(item.RawCapabilities))
                            continue;

                        bool exists = settings.CapabilitiesCache.Any(x =>
                            string.Equals(x.DevicePath, item.DevicePath, StringComparison.OrdinalIgnoreCase));
                        if (!exists)
                        {
                            settings.CapabilitiesCache.Add(item);
                            merged = true;
                        }
                    }
                }

                try { File.Delete(legacyPath); } catch { }
                return merged;
            }
            catch
            {
                return false;
            }
        }

        public static void Save(AppSettings? settings = null)
        {
            lock (_sync)
            {
                if (settings != null)
                    _current = settings;
                else
                    _current ??= LoadLocked();

                SaveInternalLocked(_current);
            }
        }

        public static List<PersistedCapabilityItem> GetCapabilitiesSnapshot()
        {
            lock (_sync)
            {
                _current ??= LoadLocked();
                return _current.CapabilitiesCache.Select(x => new PersistedCapabilityItem
                {
                    DevicePath = x.DevicePath,
                    EdidName = x.EdidName,
                    RawCapabilities = x.RawCapabilities,
                    UpdatedAtUtc = x.UpdatedAtUtc
                }).ToList();
            }
        }

        public static void ReplaceCapabilitiesCache(List<PersistedCapabilityItem> items)
        {
            lock (_sync)
            {
                _current ??= LoadLocked();
                _current.CapabilitiesCache = items;
                SaveInternalLocked(_current);
            }
        }

        private static void SaveInternalLocked(AppSettings settings)
        {
            string json = JsonSerializer.Serialize(settings, JsonOptions);
            if (TryWrite(GetPrimaryPath(), json))
                return;

            try
            {
                TryWrite(GetFallbackPath(), json);
            }
            catch (Exception ex)
            {
                Logger.LogError("AppSettings.SaveFallback", ex);
            }
        }

        private static bool TryWrite(string path, string content)
        {
            try
            {
                string tempPath = path + ".tmp";
                File.WriteAllText(tempPath, content);
                File.Move(tempPath, path, overwrite: true);
                return true;
            }
            catch
            {
                return false;
            }
        }
    }
}
