namespace MoniVCP
{
    internal static class CapabilitiesCache
    {
        internal sealed class CacheEntry
        {
            public string? EdidName { get; init; }
            public string? RawCapabilities { get; init; }
            public ParsedCapabilities? Parsed { get; init; }
            public DateTime UpdatedAtUtc { get; init; }
            public bool QueriedThisSession { get; set; }
            public bool Succeeded { get; init; }
            public bool FromDiskCache { get; init; }
        }

        private static readonly object _sync = new();
        private static readonly Dictionary<string, CacheEntry> _entries = new(StringComparer.OrdinalIgnoreCase);
        private static bool _loaded;

        private static void EnsureLoadedLocked()
        {
            if (_loaded)
                return;

            _loaded = true;

            try
            {
                var items = AppSettings.GetCapabilitiesSnapshot();
                foreach (var item in items)
                {
                    if (string.IsNullOrWhiteSpace(item.DevicePath) || string.IsNullOrWhiteSpace(item.RawCapabilities))
                        continue;

                    var parsed = CapabilitiesParser.Parse(item.RawCapabilities);
                    _entries[item.DevicePath] = new CacheEntry
                    {
                        EdidName = item.EdidName,
                        RawCapabilities = item.RawCapabilities,
                        Parsed = parsed,
                        UpdatedAtUtc = item.UpdatedAtUtc,
                        QueriedThisSession = false,
                        Succeeded = true,
                        FromDiskCache = true
                    };
                }

                if (_entries.Count > 0)
                {
                    Logger.Log($"Loaded {_entries.Count} cached monitor capability record(s) from settings.json.");
                }
            }
            catch (Exception ex)
            {
                Logger.LogError("CapabilitiesCache.Load", ex);
            }
        }

        public static bool TryGet(string devicePath, out CacheEntry entry)
        {
            lock (_sync)
            {
                EnsureLoadedLocked();
                return _entries.TryGetValue(devicePath, out entry!);
            }
        }

        public static void SaveSuccess(string devicePath, string edidName, string rawCapabilities, ParsedCapabilities parsed)
        {
            lock (_sync)
            {
                EnsureLoadedLocked();
                _entries[devicePath] = new CacheEntry
                {
                    EdidName = edidName,
                    RawCapabilities = rawCapabilities,
                    Parsed = parsed,
                    UpdatedAtUtc = DateTime.UtcNow,
                    QueriedThisSession = true,
                    Succeeded = true,
                    FromDiskCache = false
                };

                var payload = _entries
                    .Where(kv => kv.Value.Succeeded && !string.IsNullOrWhiteSpace(kv.Value.RawCapabilities))
                    .Select(kv => new PersistedCapabilityItem
                    {
                        DevicePath = kv.Key,
                        EdidName = kv.Value.EdidName ?? string.Empty,
                        RawCapabilities = kv.Value.RawCapabilities!,
                        UpdatedAtUtc = kv.Value.UpdatedAtUtc
                    })
                    .ToList();

                AppSettings.ReplaceCapabilitiesCache(payload);
            }
        }

        public static void MarkFailure(string devicePath)
        {
            lock (_sync)
            {
                EnsureLoadedLocked();
                if (_entries.TryGetValue(devicePath, out var existing) && existing.Succeeded)
                {
                    // Preserve last known valid cached capabilities instead of wiping them on a transient read failure.
                    existing.QueriedThisSession = true;
                    return;
                }

                _entries[devicePath] = new CacheEntry
                {
                    QueriedThisSession = true,
                    Succeeded = false,
                    FromDiskCache = false
                };
            }
        }

        public static void Invalidate(string? devicePath = null)
        {
            lock (_sync)
            {
                EnsureLoadedLocked();
                if (devicePath == null)
                {
                    foreach (var entry in _entries.Values)
                        entry.QueriedThisSession = false;
                    return;
                }

                if (_entries.TryGetValue(devicePath, out var single))
                    single.QueriedThisSession = false;
            }
        }
    }
}
