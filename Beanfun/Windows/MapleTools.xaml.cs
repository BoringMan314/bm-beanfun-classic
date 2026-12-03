using System;
using System.IO;
using System.Windows;

namespace Beanfun
{
    /// <summary>
    /// MapleTools.xaml 的互動邏輯
    /// </summary>
    public partial class MapleTools : Window
    {
        public MapleTools()
        {
            InitializeComponent();
        }

        private void Window_MouseLeftButtonDown(
            object sender,
            System.Windows.Input.MouseButtonEventArgs e
        )
        {
            this.DragMove();
        }

        private void btn_PlayerReport_Click(object sender, RoutedEventArgs e)
        {
            if (App.LoginRegion == "HK")
                MessageBox.Show(TryFindResource("MsgPlayerReport") as string);
            new WebBrowser(
                "https://event.beanfun.com/customerservice/PluginReporting/PluginBoard/PluginBoardJQ.aspx"
            ).Show();
        }

        private void btn_VideoReport_Click(object sender, RoutedEventArgs e)
        {
            new WebBrowser(
                "https://beanfun-event.beanfun.com/EventAD_Mobile/EventAD?eventAdId=3453"
            ).Show();
        }

        private void btn_EquipCalculator_Click(object sender, RoutedEventArgs e)
        {
            new EquipCalculator().Show();
        }

        private void btn_CoreCaculator_Click(object sender, RoutedEventArgs e)
        {
            new CoreCalculator().Show();
        }

        private void btn_Recycling_Click(object sender, RoutedEventArgs e)
        {
            MessageBoxResult result = MessageBox.Show(
                TryFindResource("MsgRecycling") as string,
                "",
                MessageBoxButton.YesNo
            );

            if (result != MessageBoxResult.Yes)
                return;

            string gamePath = App.MainWnd?.settingPage?.t_GamePath?.Text;
            if (string.IsNullOrWhiteSpace(gamePath) || !File.Exists(gamePath))
            {
                MessageBox.Show(TryFindResource("MsgRecyclingNoGamePath") as string);
                return;
            }

            string gameDirPath = Path.GetDirectoryName(gamePath);
            if (string.IsNullOrWhiteSpace(gameDirPath) || !Directory.Exists(gameDirPath))
            {
                MessageBox.Show(TryFindResource("MsgRecyclingNoGamePath") as string);
                return;
            }

            DirectoryInfo gameDir = new DirectoryInfo(gameDirPath);
            bool hasFailure = false;

            string[] dirList = new string[]
            {
                "blob_storage",
                "GPUCache",
                "VideoDecodeStats",
                "XignCode",
            };

            foreach (string dir in dirList)
            {
                if (!Directory.Exists(Path.Combine(gameDir.FullName, dir)))
                    continue;
                try
                {
                    Directory.Delete(Path.Combine(gameDir.FullName, dir), true);
                }
                catch
                {
                    hasFailure = true;
                }
            }

            try
            {
                foreach (DirectoryInfo di in gameDir.GetDirectories()) // 刪更新失敗的快取資料夾
                {
                    if (di.Name.EndsWith(".$$$"))
                    {
                        try
                        {
                            di.Delete(true);
                        }
                        catch
                        {
                            hasFailure = true;
                        }
                    }
                }
            }
            catch
            {
                hasFailure = true;
            }

            try
            {
                foreach (FileInfo fi in gameDir.GetFiles()) // 刪傾印與多餘 DLL
                {
                    if (
                        fi.Name.EndsWith(".dmp", StringComparison.OrdinalIgnoreCase)
                        || string.Equals(
                            fi.Name,
                            "localeemulator.dll",
                            StringComparison.OrdinalIgnoreCase
                        )
                        || string.Equals(
                            fi.Name,
                            "loaderdll.dll",
                            StringComparison.OrdinalIgnoreCase
                        )
                    )
                    {
                        try
                        {
                            fi.Delete();
                        }
                        catch
                        {
                            hasFailure = true;
                        }
                    }
                }
            }
            catch
            {
                hasFailure = true;
            }

            MessageBox.Show(
                TryFindResource(hasFailure ? "MsgRecyclingFailed" : "MsgRecyclingDone") as string
            );
        }
    }
}
