using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Windows;
using Microsoft.Win32;

namespace ThawTest
{
    public partial class MainWindow : Window
    {
        private const string MainExeName = "刘德华解冻进度.exe";
        private const string RegPath = @"Software\LiuDehuaThaw";

        public MainWindow()
        {
            InitializeComponent();
            TimeBox.Text = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            RefreshInfo();
        }

        private void RefreshInfo()
        {
            try
            {
                DateTime sf = NextSpringFestival(DateTime.Now);
                InfoText.Text = string.Format(
                    "主程序需与本工具同目录 · 下一个春节 {0:yyyy-MM-dd}\n\n" +
                    "看跨年按钮 → 勾「强制显示按钮」\n" +
                    "看完整流程 → 再加勾「启动后自动点击」",
                    sf);
            }
            catch
            {
                InfoText.Text = "把主程序 " + MainExeName + " 放在本工具同一目录。";
            }
        }

        private static DateTime NextSpringFestival(DateTime from)
        {
            var cal = new ChineseLunisolarCalendar();
            int year = cal.GetYear(from);
            DateTime sf = cal.ToDateTime(year, 1, 1, 0, 0, 0, 0);
            if (from >= sf)
            {
                sf = cal.ToDateTime(year + 1, 1, 1, 0, 0, 0, 0);
            }
            return sf;
        }

        private void FillNow_Click(object sender, RoutedEventArgs e)
        {
            TimeBox.Text = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
        }

        private void FillEve_Click(object sender, RoutedEventArgs e)
        {
            SetTime(NextSpringFestival(DateTime.Now).AddMinutes(-1));
        }

        private void FillMidnight_Click(object sender, RoutedEventArgs e)
        {
            SetTime(NextSpringFestival(DateTime.Now).AddSeconds(10));
        }

        private void FillNextDay_Click(object sender, RoutedEventArgs e)
        {
            SetTime(NextSpringFestival(DateTime.Now).AddDays(1).AddHours(12));
        }

        private void SetTime(DateTime value)
        {
            TimeBox.Text = value.ToString("yyyy-MM-dd HH:mm:ss");
            StatusText.Text = "";
        }

        private void Launch_Click(object sender, RoutedEventArgs e)
        {
            string dir = AppDomain.CurrentDomain.BaseDirectory;
            string exe = Path.Combine(dir, MainExeName);
            Log("launch requested, dir=" + dir);
            Log("exe exists=" + File.Exists(exe));

            if (!File.Exists(exe))
            {
                StatusText.Text = "找不到主程序：" + exe;
                Log("abort: exe not found");
                return;
            }

            DateTime fake;
            if (!DateTime.TryParse(TimeBox.Text.Trim(), out fake))
            {
                StatusText.Text = "时间格式不对，示例：2027-02-06 00:00:10";
                Log("abort: bad time '" + TimeBox.Text + "'");
                return;
            }

            if (ClearBox.IsChecked == true)
            {
                ClearState();
                Log("state cleared");
            }

            try
            {
                var psi = new ProcessStartInfo(exe)
                {
                    UseShellExecute = false,
                    WorkingDirectory = dir,
                    Arguments = "--fake-now \"" + fake.ToString("yyyy-MM-dd HH:mm:ss") + "\"" +
                                (ForceAwaitBox.IsChecked == true ? " --force-awaiting" : string.Empty) +
                                (AutoClickBox.IsChecked == true ? " --autoclick" : string.Empty)
                };

                Process proc = Process.Start(psi);
                Log("started pid=" + (proc != null ? proc.Id : 0) + " fake=" + fake.ToString("yyyy-MM-dd HH:mm:ss"));
                StatusText.Text = "已启动 · 模拟时间 " + fake.ToString("yyyy-MM-dd HH:mm:ss");
            }
            catch (Exception ex)
            {
                StatusText.Text = "启动失败：" + ex.Message;
                Log("exception: " + ex);
            }
        }

        private static void Log(string message)
        {
            try
            {
                File.AppendAllText(
                    Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "test_log.txt"),
                    DateTime.Now.ToString("HH:mm:ss.fff") + "  " + message + Environment.NewLine);
            }
            catch
            {
            }
        }

        public void AutoLaunch()
        {
            Launch_Click(null, null);
        }

        private void ClearOnly_Click(object sender, RoutedEventArgs e)
        {
            ClearState();
            StatusText.Text = "已清除跨年记录，下次启动会重新判断是否弹按钮。";
        }

        private static void ClearState()
        {
            try
            {
                Registry.CurrentUser.DeleteSubKeyTree(RegPath, false);
            }
            catch
            {
            }
        }
    }
}
