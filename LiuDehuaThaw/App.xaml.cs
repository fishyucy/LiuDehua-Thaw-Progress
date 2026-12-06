using System;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace LiuDehuaThaw
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            string shotPath = null;
            string shotMode = string.Empty;

            int index = 0;
            while (index < e.Args.Length)
            {
                string arg = e.Args[index];

                if (arg == "--fake-now" && index + 1 < e.Args.Length)
                {
                    // 测试面板通过命令行传参，避免 ProcessStartInfo.EnvironmentVariables
                    // 在 .NET Framework 下遇到 HTTPS_PROXY/https_proxy 这类大小写重复键时抛异常。
                    Environment.SetEnvironmentVariable("LDH_FAKE_NOW", e.Args[index + 1]);
                    index += 2;
                    continue;
                }

                if (arg == "--autoclick")
                {
                    Environment.SetEnvironmentVariable("LDH_AUTO_CLICK", "1");
                    index++;
                    continue;
                }

                if (arg == "--force-awaiting")
                {
                    Environment.SetEnvironmentVariable("LDH_FORCE_AWAITING", "1");
                    index++;
                    continue;
                }

                if (arg == "--shot" && index + 1 < e.Args.Length)
                {
                    shotPath = e.Args[index + 1];
                    if (index + 2 < e.Args.Length && !e.Args[index + 2].StartsWith("--"))
                    {
                        shotMode = e.Args[index + 2];
                        index += 3;
                    }
                    else
                    {
                        index += 2;
                    }
                    continue;
                }

                index++;
            }

            var win = new MainWindow();
            win.Show();

            if (shotPath != null)
            {
                bool finale = shotMode == "finale";
                int delay = 1100;
                if (shotMode == "late") delay = 4300;
                else if (shotMode == "after") delay = 6500;

                var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(delay) };
                timer.Tick += (s, a) =>
                {
                    timer.Stop();
                    if (finale)
                    {
                        win.PreviewFinale();
                        var shot = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(900) };
                        shot.Tick += (s2, a2) =>
                        {
                            shot.Stop();
                            Capture(win, shotPath);
                            Shutdown();
                        };
                        shot.Start();
                        return;
                    }
                    Capture(win, shotPath);
                    Shutdown();
                };
                timer.Start();
            }
        }

        private static void Capture(Window win, string target)
        {
            try
            {
                var root = (FrameworkElement)win.Content;
                int w = (int)Math.Max(1, root.ActualWidth);
                int h = (int)Math.Max(1, root.ActualHeight);

                var bmp = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32);
                bmp.Render(root);

                var enc = new PngBitmapEncoder();
                enc.Frames.Add(BitmapFrame.Create(bmp));
                using (var fs = File.Create(target))
                {
                    enc.Save(fs);
                }

                var sb = new StringBuilder();
                DateTime now = DateTime.Now;
                DateTime last, next;
                int nextYear;
                double p = SpringFestival.Progress(now, out last, out next, out nextYear);
                sb.AppendLine("now        = " + now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture));
                sb.AppendLine("lastSF     = " + last.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture));
                sb.AppendLine("nextSF     = " + next.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture));
                sb.AppendLine("periodDays = " + (next - last).TotalDays.ToString("0.##", CultureInfo.InvariantCulture));
                sb.AppendLine("elapsedDay = " + (now - last).TotalDays.ToString("0.###", CultureInfo.InvariantCulture));
                sb.AppendLine("progress   = " + (p * 100).ToString("0.000", CultureInfo.InvariantCulture) + "%");
                sb.AppendLine("temp       = " + (-18.0 * (1 - p)).ToString("0.00", CultureInfo.InvariantCulture) + " C");
                sb.AppendLine("nextYearGZ = " + SpringFestival.GanZhi(nextYear));
                sb.AppendLine("leftDays   = " + (int)(next - now).TotalDays);
                sb.AppendLine("window     = " + (int)root.ActualWidth + " x " + (int)root.ActualHeight);

                sb.AppendLine();
                sb.AppendLine("[跨年边界自检]");
                DateTime[] probes =
                {
                    new DateTime(2026, 1, 15),
                    new DateTime(2026, 2, 16),
                    new DateTime(2026, 2, 17),
                    new DateTime(2026, 11, 7),
                    new DateTime(2027, 1, 1),
                    new DateTime(2027, 2, 5),
                    new DateTime(2027, 2, 6),
                    new DateTime(2028, 1, 25),
                    new DateTime(2030, 6, 1),
                    new DateTime(2035, 3, 1),
                    new DateTime(2048, 12, 31)
                };
                foreach (DateTime d in probes)
                {
                    DateTime a, b;
                    int ny;
                    double pp = SpringFestival.Progress(d, out a, out b, out ny);
                    sb.AppendLine(string.Format("{0:yyyy-MM-dd}  [{1:yyyy-MM-dd} .. {2:yyyy-MM-dd}]  {3,6:0.00}%  下一个 {4} 年",
                        d, a, b, pp * 100.0, SpringFestival.GanZhi(ny)));
                }

                File.WriteAllText(Path.ChangeExtension(target, ".txt"), sb.ToString(), Encoding.UTF8);
            }
            catch (Exception ex)
            {
                File.WriteAllText(target + ".err.txt", ex.ToString(), Encoding.UTF8);
            }
        }
    }
}
