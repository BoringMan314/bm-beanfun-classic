using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Markup;

namespace Beanfun
{
    class I18n
    {
        private static readonly log4net.ILog log = log4net.LogManager.GetLogger(
            typeof(I18n)
        );

        public static string CultureName { get; set; }
        public static List<string> CultureArray { get; } = new List<string>();

        internal static void LoadLanguage(string lang = null)
        {
            CultureInfo currentCultureInfo;
            if (lang == null)
                currentCultureInfo = CultureInfo.CurrentUICulture;
            else
            {
                try
                {
                    currentCultureInfo = CultureInfo.GetCultureInfo(lang);
                }
                catch (CultureNotFoundException ex)
                {
                    log.Warn($"Unsupported language '{lang}'; using system language.", ex);
                    currentCultureInfo = CultureInfo.CurrentUICulture;
                }
            }

            CultureName = currentCultureInfo.Name;
            CultureArray.Clear();
            while (true)
            {
                if (string.IsNullOrEmpty(currentCultureInfo.Name))
                    break;
                CultureArray.Insert(0, currentCultureInfo.Name);
                currentCultureInfo = currentCultureInfo.Parent;
            }

            ResourceDictionary defaultDict = null;
            if (Application.Current.Resources.MergedDictionaries.Count > 0)
                defaultDict = Application.Current.Resources.MergedDictionaries[0];
            Application.Current.Resources.MergedDictionaries.Clear();
            if (defaultDict != null)
                Application.Current.Resources.MergedDictionaries.Add(defaultDict);

            var langDir = Path.Combine(AppContext.BaseDirectory, @"Lang\");
            string assemblyName = typeof(App).Assembly.GetName().Name;
            foreach (string cultureName in CultureArray)
            {
                ResourceDictionary dictionary = null;
                string langPath = Path.Combine(langDir, cultureName + ".xaml");
                try
                {
                    if (File.Exists(langPath))
                    {
                        using (FileStream stream = File.OpenRead(langPath))
                        {
                            dictionary = XamlReader.Load(stream) as ResourceDictionary;
                        }
                    }
                }
                catch (Exception ex)
                {
                    log.Warn($"Failed to load language file '{langPath}'.", ex);
                }

                if (
                    dictionary == null
                    && !cultureName.Equals("zh", StringComparison.OrdinalIgnoreCase)
                )
                {
                    try
                    {
                        dictionary = new ResourceDictionary
                        {
                            Source = new Uri(
                                $@"/{assemblyName};component/Lang/{cultureName}.xaml",
                                UriKind.Relative
                            ),
                        };
                    }
                    catch (Exception ex)
                    {
                        log.Debug($"No embedded language dictionary for '{cultureName}'.", ex);
                    }
                }

                if (dictionary != null)
                    Application.Current.Resources.MergedDictionaries.Add(dictionary);
            }

            if (Application.Current.Resources.MergedDictionaries.Count <= 0)
                throw new Exception("No language file.");
        }

        internal static string ToSimplified(string argSource)
        {
            if (!CultureArray.Contains("zh-Hans"))
                return argSource;
            var t = new String(' ', argSource.Length);
            WindowsAPI.LCMapStringW(
                CultureInfo.CurrentUICulture.LCID,
                (int)WindowsAPI.dwMapFlags.LCMAP_SIMPLIFIED_CHINESE,
                argSource,
                argSource.Length,
                t,
                argSource.Length
            );
            return t;
        }
    }
}
