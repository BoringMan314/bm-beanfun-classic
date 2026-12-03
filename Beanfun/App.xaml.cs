using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;

namespace Beanfun
{
    /// <summary>
    /// App.xaml 的互動邏輯
    /// </summary>
    public partial class App : Application
    {
        public static readonly Version OSVersion = Environment.OSVersion.Version;
        public static readonly Version WinVista = new Version(6, 0);
        public static readonly Version Win7 = new Version(6, 1);
        public static readonly Version Win8 = new Version(6, 2);
        public static readonly Version Win10 = new Version(10, 0);
        public static readonly Version Win11 = new Version(10, 0, 22000, 0);

        public static MainWindow MainWnd
        {
            get
            {
                Window wnd = Current.MainWindow;
                if (wnd != null && (typeof(MainWindow) == wnd.GetType()))
                    return (MainWindow)wnd;
                else
                    return null;
            }
        }

        public static string LoginRegion = ConfigAppSettings.GetValue("loginRegion", "TW");
        public static int LoginMethod = int.Parse(ConfigAppSettings.GetValue("loginMethod", "0"));

        private void Main(object sender, StartupEventArgs e)
        {
            ConfigureLogging();
            WindowsAPI.AttachConsole(-1);

            if (bool.Parse(ConfigAppSettings.GetValue("disableHardwareAcceleration", "false")))
                RenderOptions.ProcessRenderMode = RenderMode.SoftwareOnly;

            I18n.LoadLanguage(ConfigAppSettings.GetValue("Language", null));

            StartupUri = new Uri("MainWindow.xaml", UriKind.RelativeOrAbsolute);
        }

        private static void ConfigureLogging()
        {
            try
            {
                string logDirectory = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "BeanfunClassic",
                    "Logs"
                );
                Directory.CreateDirectory(logDirectory);

                var appender = new log4net.Appender.RollingFileAppender
                {
                    File = Path.Combine(logDirectory, "Beanfun.log"),
                    AppendToFile = true,
                    RollingStyle = log4net.Appender.RollingFileAppender.RollingMode.Size,
                    MaxSizeRollBackups = 3,
                    MaximumFileSize = "5MB",
                    StaticLogFileName = true,
                    Layout = new log4net.Layout.PatternLayout(
                        "%date %-5level %logger - %message%newline%exception"
                    ),
                };
                appender.ActivateOptions();
                log4net.Config.BasicConfigurator.Configure(appender);
            }
            catch (Exception ex)
            {
                Debug.WriteLine("Failed to initialize application logging: " + ex.Message);
            }
        }

        private void Application_Exit(object sender, ExitEventArgs e)
        {
            if (MainWnd != null && MainWnd.bfClient != null)
                try
                {
                    MainWnd.bfClient.Logout();
                }
                catch { }
        }

        public static string ConvertVersion(Version version)
        {
            if (version < new Version(4, 1))
                return $"{version.Major}.{version.Minor}.{version.Build}({version.Revision})";

            DateTime buildDate = new DateTime(2000, 1, 1)
                .AddDays(version.Build)
                .AddSeconds(version.Revision * 2);

            string timestamp = buildDate.ToString("yyMMddHHmm");

            if (version.Build < 1000) // Build < 1000 視為修補號，不是日期戳
            {
                return $"{version.Major}.{version.Minor}.{version.Build}({timestamp})";
            }
            else
            {
                return $"{version.Major}.{version.Minor}({timestamp})";
            }
        }

        internal static string AssemblyVersion
        {
            get
            {
                var attr = Assembly
                    .GetExecutingAssembly()
                    .GetCustomAttribute<AssemblyInformationalVersionAttribute>();
                if (attr != null && !string.IsNullOrEmpty(attr.InformationalVersion))
                {
                    string ver = attr.InformationalVersion;

                    int plusIndex = ver.IndexOf('+');
                    if (plusIndex > 0)
                        ver = ver.Substring(0, plusIndex);

                    return ver;
                }

                return ConvertVersion(Assembly.GetExecutingAssembly().GetName().Version);
            }
        }

        public static readonly string AppDir = Path.GetDirectoryName(
            Process.GetCurrentProcess().MainModule.FileName
        );

        public static int ReleaseResource(string file)
        {
            string path = Path.Combine(AppDir, file);
            using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(file))
            {
                if (stream != null)
                {
                    byte[] resourceBytes;
                    using (var reader = new BinaryReader(stream))
                        resourceBytes = reader.ReadBytes((int)stream.Length);
                    if (
                        File.Exists(path)
                        && File.ReadAllBytes(path).SequenceEqual(resourceBytes)
                    )
                        return 0;

                    string dir = Path.GetDirectoryName(path);
                    if (!Directory.Exists(dir))
                        Directory.CreateDirectory(dir);

                    string tempPath = path + ".tmp";
                    File.WriteAllBytes(tempPath, resourceBytes);
                    File.Move(tempPath, path, true);
                    return 1;
                }
            }
            return -1;
        }
    }
}
