using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace ThawTest
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            var win = new MainWindow();
            win.Show();

            if (e.Args.Length >= 1 && e.Args[0] == "--auto")
            {
                var auto = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(700) };
                auto.Tick += (s, a) =>
                {
                    auto.Stop();
                    win.AutoLaunch();
                    win.Close();
                };
                auto.Start();
            }

            if (e.Args.Length >= 2 && e.Args[0] == "--shot")
            {
                string target = e.Args[1];
                var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(900) };
                timer.Tick += (s, a) =>
                {
                    timer.Stop();
                    try
                    {
                        var root = (FrameworkElement)win.Content;
                        var bmp = new RenderTargetBitmap(
                            (int)Math.Max(1, root.ActualWidth),
                            (int)Math.Max(1, root.ActualHeight),
                            96, 96, PixelFormats.Pbgra32);
                        bmp.Render(root);

                        var enc = new PngBitmapEncoder();
                        enc.Frames.Add(BitmapFrame.Create(bmp));
                        using (var fs = File.Create(target))
                        {
                            enc.Save(fs);
                        }
                    }
                    catch (Exception ex)
                    {
                        File.WriteAllText(target + ".err.txt", ex.ToString());
                    }
                    Shutdown();
                };
                timer.Start();
            }
        }
    }
}
