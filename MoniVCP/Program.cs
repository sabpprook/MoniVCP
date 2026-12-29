namespace MoniVCP
{
    internal static class Program
    {
        public const string ShowCardMessageName = "MoniVCP_ShowControlCard";
        private const string SingleInstanceMutexName = "Local\\MoniVCP_SingleInstance_Mutex";

        /// <summary>
        ///  The main entry point for the application.
        /// </summary>
        [STAThread]
        static void Main()
        {
            using var singleInstanceMutex = new Mutex(true, SingleInstanceMutexName, out bool createdNew);
            if (!createdNew)
            {
                Logger.Log("Another instance is already running; signaling existing instance to show control card.");
                uint msg = DDCNative.RegisterWindowMessage(ShowCardMessageName);
                if (msg != 0)
                {
                    DDCNative.PostMessage(DDCNative.HWND_BROADCAST, msg, IntPtr.Zero, IntPtr.Zero);
                }
                return;
            }

            try
            {
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
                Application.ThreadException += (sender, e) =>
                {
                    Logger.LogError("Application.ThreadException", e.Exception);
                };
                AppDomain.CurrentDomain.UnhandledException += (sender, e) =>
                {
                    Logger.LogError("AppDomain.UnhandledException", e.ExceptionObject as Exception);
                };
                TaskScheduler.UnobservedTaskException += (sender, e) =>
                {
                    Logger.LogError("TaskScheduler.UnobservedTaskException", e.Exception);
                    e.SetObserved();
                };

                var settings = AppSettings.Current;
                Logger.IsEnabled = settings.EnableLogging;
                Logger.Log($"MoniVCP starting. BaseDir='{AppContext.BaseDirectory}', LogFile='{Logger.LogFilePath}'");

                ApplicationConfiguration.Initialize();
                Application.Run(new Form1());
            }
            finally
            {
                singleInstanceMutex.ReleaseMutex();
            }
        }
    }
}
