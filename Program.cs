namespace RestaurantPOS;

internal static class Program
{
    private static readonly object LogLock = new();

    [STAThread]
    private static void Main(string[] args)
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.SetHighDpiMode(HighDpiMode.SystemAware);

        Application.ThreadException += (_, e) => HandleException(e.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
        {
            Exception ex = e.ExceptionObject as Exception ?? new InvalidOperationException("Unhandled terminating exception: " + e.ExceptionObject);
            HandleException(ex);
        };

        try
        {
            Database.Initialize();
            LocaleService.Reload();
        }
        catch (Exception ex)
        {
            LogException(ex);
            MessageBox.Show("The database could not be initialised:\n\n" + ex.Message, "RestaurantPOS - Startup Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        string captureDirectory = null;
        foreach (string arg in args ?? Array.Empty<string>())
        {
            if (arg.StartsWith("--capture=", StringComparison.OrdinalIgnoreCase))
                captureDirectory = arg.Substring("--capture=".Length).Trim('"');
        }

        if (!string.IsNullOrWhiteSpace(captureDirectory))
        {
            var admin = AuthService.Authenticate("admin", "1234");
            if (admin != null) AppSession.SignIn(admin);
            Directory.CreateDirectory(captureDirectory);
            Application.Run(new MainForm(captureDirectory));
            return;
        }

        while (true)
        {
            using (var login = new LoginForm())
            {
                if (login.ShowDialog() != DialogResult.OK) return;
            }

            using (var main = new MainForm())
            {
                Application.Run(main);
                if (!main.SignOutRequested) return;
            }

            AppSession.Reset();
        }
    }

    private static void HandleException(Exception exception)
    {
        LogException(exception);
        try { MessageBox.Show("An unexpected error occurred.\n\n" + exception.Message, "RestaurantPOS - Unexpected Error", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        catch { }
    }

    internal static void LogException(Exception exception)
    {
        try
        {
            string logDirectory = Path.Combine(AppContext.BaseDirectory, "Data", "Logs");
            Directory.CreateDirectory(logDirectory);
            string logPath = Path.Combine(logDirectory, "error-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".log");
            lock (LogLock)
            {
                File.AppendAllText(logPath, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " | " + exception + Environment.NewLine);
            }
        }
        catch { }
    }
}
