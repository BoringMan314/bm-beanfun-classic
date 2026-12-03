using System.IO;
using Microsoft.Web.WebView2.Wpf;

namespace Beanfun
{
    internal static class WebView2Helper
    {
        internal static CoreWebView2CreationProperties CreateCreationProperties()
        {
            var properties = new CoreWebView2CreationProperties
            {
                UserDataFolder = Path.Combine(
                    Path.GetTempPath(),
                    "BeanfunClassic",
                    "WebView2"
                ),
            };

            if (bool.Parse(ConfigAppSettings.GetValue("disableHardwareAcceleration", "false")))
                properties.AdditionalBrowserArguments = "--disable-gpu --disable-gpu-compositing";

            return properties;
        }
    }
}
