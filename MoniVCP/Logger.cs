using System.Diagnostics;
using System.Text;

namespace MoniVCP
{
    internal static class Logger
    {
        private const long MaxLogBytes = 1024 * 1024; // 1 MB
        private static readonly object _logLock = new();
        private static readonly Encoding Utf8NoBom = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
        private static string? _logFilePath;

        public static volatile bool IsEnabled = true;

        public static string LogFilePath => ResolveLogPath();

        private static string ResolveLogPath()
        {
            if (_logFilePath != null)
                return _logFilePath;

            try
            {
                string candidate = Path.Combine(AppContext.BaseDirectory, "DDC.log");
                using (File.Open(candidate, FileMode.Append, FileAccess.Write, FileShare.ReadWrite)) { }
                _logFilePath = candidate;
                return _logFilePath;
            }
            catch
            {
                _logFilePath = Path.Combine(Path.GetTempPath(), "MoniVCP_DDC.log");
                return _logFilePath;
            }
        }

        public static void Log(string message)
        {
            if (!IsEnabled)
                return;

            string line = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [DDC] {message}";
            Debug.WriteLine(line);

            try
            {
                lock (_logLock)
                {
                    string path = ResolveLogPath();
                    if (File.Exists(path) && new FileInfo(path).Length > MaxLogBytes)
                    {
                        string backup = path + ".old";
                        if (File.Exists(backup))
                            File.Delete(backup);
                        File.Move(path, backup);
                    }

                    using var fs = new FileStream(path, FileMode.Append, FileAccess.Write, FileShare.ReadWrite);
                    using var writer = new StreamWriter(fs, Utf8NoBom);
                    writer.WriteLine(line);
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[DDC] Logging I/O failed: {ex}");
            }
        }

        public static void LogError(string context, Exception? ex)
        {
            Log($"ERROR ({context}): {ex?.ToString() ?? "Unknown exception"}");
        }
    }
}
