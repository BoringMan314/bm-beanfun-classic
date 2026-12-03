using System.Configuration;
using System.IO;

namespace Beanfun
{
    class ConfigAppSettings
    {
        private static readonly log4net.ILog log = log4net.LogManager.GetLogger(
            typeof(ConfigAppSettings)
        );

        public static void SetValue(string key, string value)
        {
            try
            {
                ExeConfigurationFileMap map = new ExeConfigurationFileMap();
                map.ExeConfigFilename =
                    System.Environment.GetFolderPath(
                        System.Environment.SpecialFolder.ApplicationData
                    ) + "\\BeanfunClassic\\Config.xml";
                Directory.CreateDirectory(Path.GetDirectoryName(map.ExeConfigFilename));
                Configuration config = ConfigurationManager.OpenMappedExeConfiguration(
                    map,
                    ConfigurationUserLevel.None
                );
                if (config.AppSettings.Settings[key] == null)
                {
                    if (value != null)
                        config.AppSettings.Settings.Add(key, value);
                }
                else
                {
                    if (value == null)
                        config.AppSettings.Settings.Remove(key);
                    else
                        config.AppSettings.Settings[key].Value = value;
                }
                config.Save(ConfigurationSaveMode.Modified);
                ConfigurationManager.RefreshSection("appSettings");
            }
            catch (System.Exception ex)
            {
                log.Error("Failed to save application settings.", ex);
            }
        }

        public static string GetValue(string key, string def)
        {
            string value;
            try
            {
                ExeConfigurationFileMap map = new ExeConfigurationFileMap();
                map.ExeConfigFilename =
                    System.Environment.GetFolderPath(
                        System.Environment.SpecialFolder.ApplicationData
                    ) + "\\BeanfunClassic\\Config.xml";
                Configuration config = ConfigurationManager.OpenMappedExeConfiguration(
                    map,
                    ConfigurationUserLevel.None
                );
                value =
                    config.AppSettings.Settings[key] == null
                        ? def
                        : config.AppSettings.Settings[key].Value;
            }
            catch (System.Exception ex)
            {
                log.Warn("Failed to load application settings; using defaults.", ex);
                value = def;
            }
            return value;
        }
    }
}
