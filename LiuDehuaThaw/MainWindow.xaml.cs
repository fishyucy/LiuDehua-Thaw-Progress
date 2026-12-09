using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Resources;
using System.Windows.Threading;

namespace LiuDehuaThaw
{
    public partial class MainWindow : Window
    {
        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

        private const int DwmwaUseImmersiveDarkMode = 20;
        private const int DwmwaWindowCornerPreference = 33;
        private const int DwmwcpRound = 2;

        private readonly DispatcherTimer _timer;
        private bool _busy;
        private bool _finaleArmed = true;
        private DateTime _confirmed;
        private DateTime? _awaitingFor;
        private int _decimals;
        private EventHandler _refreezeHook;

        private static readonly double? ForcedProgress = ReadForcedProgress();
        private static bool ForcedAwaiting =
            Environment.GetEnvironmentVariable("LDH_FORCE_AWAITING") == "1";
        private static readonly bool AutoClick =
            Environment.GetEnvironmentVariable("LDH_AUTO_CLICK") == "1";
        private bool _autoClicked;

        private static readonly DateTime? FakeNow = ReadFakeNow();

        private static DateTime Now
        {
            get { return FakeNow ?? DateTime.Now; }
        }

        private static DateTime? ReadFakeNow()
        {
            string raw = Environment.GetEnvironmentVariable("LDH_FAKE_NOW");
            DateTime value;
            if (!string.IsNullOrEmpty(raw) &&
                DateTime.TryParse(raw, System.Globalization.CultureInfo.InvariantCulture,
                                  System.Globalization.DateTimeStyles.None, out value))
            {
                return value;
            }
            return null;
        }

        private static double? ReadForcedProgress()
        {
            string raw = Environment.GetEnvironmentVariable("LDH_FORCE_PROGRESS");
            double value;
            if (!string.IsNullOrEmpty(raw) &&
                double.TryParse(raw, System.Globalization.NumberStyles.Float,
                                System.Globalization.CultureInfo.InvariantCulture, out value))
            {
                return Math.Max(0.0, Math.Min(1.0, value));
            }
            return null;
        }

        public MainWindow()
        {
            InitializeComponent();
            SourceInitialized += (s, e) => ApplyWindowStyle();
            Closed += (s, e) =>
            {
                if (_timer != null) _timer.Stop();
                if (_refreezeHook != null) CompositionTarget.Rendering -= _refreezeHook;
                if (_bgm != null)
                {
                    _bgm.Stop();
                    _bgm.Close();
                    _bgm = null;
                }
            };

            DateTime recent = SpringFestival.RecentOnOrBefore(Now);
            DateTime? saved = AppState.LoadConfirmedFestival();            if (!saved.HasValue || saved.Value > recent)
            {
                _confirmed = recent;
                AppState.SaveConfirmedFestival(recent);
            }
            else
            {
                _confirmed = saved.Value;
            }

            _decimals = AppState.LoadDecimals();

            _timer = new DispatcherTimer(DispatcherPriority.Render)
            {
                Interval = TimeSpan.FromMilliseconds(100)
            };
            _timer.Tick += (s, e) => Tick();

            Loaded += OnLoaded;
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            LoadAssets();
            Tick();
            StartBgm();

            Opacity = 0;
            BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(320))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            });

            _timer.Start();

            if (Environment.GetEnvironmentVariable("LDH_OPEN_PREFS") == "1")
            {
                PrecisionPanel.Visibility = Visibility.Visible;
                UpdatePrecisionButtons();
            }
        }

        private void ApplyWindowStyle()
        {
            try
            {
                IntPtr hwnd = new WindowInteropHelper(this).Handle;
                int round = DwmwcpRound;
                DwmSetWindowAttribute(hwnd, DwmwaWindowCornerPreference, ref round, sizeof(int));
                int dark = 1;
                DwmSetWindowAttribute(hwnd, DwmwaUseImmersiveDarkMode, ref dark, sizeof(int));
            }
            catch
            {
                // Win10 及以下不支持，忽略即可
            }
        }

        private MediaPlayer _bgm;
        private bool _bgmMuted;

        /// <summary>
        /// 素材按需加载：仓库不含受版权保护的图片/音频，
        /// 缺失时退回内置的渐变占位，保证仍可编译运行。
        /// </summary>
        private void LoadAssets()
        {
            BitmapImage photo = TryLoadImage("bg.jpg");
            if (photo != null)
            {
                PhotoImage.Source = photo;
                PhotoBlur.Source = photo;
                PhotoImage.Visibility = Visibility.Visible;
                PhotoBlur.Visibility = Visibility.Visible;
                PhotoPlaceholder.Visibility = Visibility.Collapsed;
            }
            else
            {
                PhotoImage.Visibility = Visibility.Collapsed;
                PhotoBlur.Visibility = Visibility.Collapsed;
                PhotoPlaceholder.Visibility = Visibility.Visible;
            }

            BitmapImage ice = TryLoadImage("ice.png");
            if (ice != null)
            {
                IceImage.Source = ice;
                IceImage.Visibility = Visibility.Visible;
                IceFallback.Visibility = Visibility.Collapsed;
            }
            else
            {
                IceImage.Visibility = Visibility.Collapsed;
                IceFallback.Visibility = Visibility.Visible;
            }
        }

        /// <summary>
        /// 素材三级回退：exe 同目录的外部文件 → 编译期内嵌资源 → null（调用方走占位）。
        /// 这样无素材版 exe 只要旁边放了图就能直接用，不必重新编译。
        /// </summary>
        private static BitmapImage TryLoadImage(string fileName)
        {
            try
            {
                string external = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, fileName);
                if (File.Exists(external))
                {
                    var bmp = new BitmapImage();
                    bmp.BeginInit();
                    bmp.CacheOption = BitmapCacheOption.OnLoad;
                    bmp.UriSource = new Uri(external, UriKind.Absolute);
                    bmp.EndInit();
                    bmp.Freeze();
                    return bmp;
                }
            }
            catch
            {
            }

            return TryGetResource("Assets/" + fileName);
        }

        private static BitmapImage TryGetResource(string relativePath)
        {
            try
            {
                StreamResourceInfo info = Application.GetResourceStream(
                    new Uri(relativePath, UriKind.Relative));
                if (info == null) return null;

                var bmp = new BitmapImage();
                bmp.BeginInit();
                bmp.StreamSource = info.Stream;
                bmp.CacheOption = BitmapCacheOption.OnLoad;
                bmp.EndInit();
                bmp.Freeze();
                return bmp;
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// 播放内嵌背景音乐。MediaPlayer 只接受文件路径，
        /// 所以先把嵌入资源释放到临时目录一次，后续启动直接复用。
        /// </summary>
        private void StartBgm()
        {
            try
            {
                string source = null;

                // 优先用 exe 同目录的 bgm.mp3，其次才是内嵌资源
                string external = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "bgm.mp3");
                if (File.Exists(external))
                {
                    source = external;
                }
                else
                {
                    StreamResourceInfo res = Application.GetResourceStream(
                        new Uri("Assets/bgm.mp3", UriKind.Relative));
                    if (res == null)
                    {
                        BgmBtn.Visibility = Visibility.Collapsed;
                        return;
                    }

                    string temp = Path.Combine(Path.GetTempPath(), "LiuDehuaThaw_bgm.mp3");

                    bool needWrite = true;
                    if (File.Exists(temp) && new FileInfo(temp).Length == res.Stream.Length)
                    {
                        needWrite = false;
                    }

                    if (needWrite)
                    {
                        using (var fs = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.Read))
                        {
                            res.Stream.CopyTo(fs);
                        }
                    }
                    res.Stream.Dispose();
                    source = temp;
                }

                _bgm = new MediaPlayer();
                _bgm.Open(new Uri(source, UriKind.Absolute));
                _bgm.Volume = 0.32;
                _bgm.MediaEnded += (s, e) =>
                {
                    if (_bgm == null) return;
                    _bgm.Position = TimeSpan.Zero;
                    _bgm.Play();
                };
                _bgm.Play();
            }
            catch
            {
                // 音乐不可用不影响进度显示
                BgmBtn.Visibility = Visibility.Collapsed;
            }
        }

        private void BgmBtn_Click(object sender, RoutedEventArgs e)
        {
            _bgmMuted = !_bgmMuted;

            if (_bgm != null)
            {
                if (_bgmMuted) _bgm.Pause();
                else _bgm.Play();
            }

            BgmBtn.Opacity = _bgmMuted ? 0.4 : 1.0;
            BgmBtn.ToolTip = _bgmMuted ? "已静音，点击播放" : "点击静音";
        }

        private string FormatPercent(double p)
        {
            double value = p * 100.0;
            if (_decimals <= 0) return Math.Round(value).ToString("0");
            return value.ToString("F" + _decimals);
        }

        private void PrecBtn_Click(object sender, RoutedEventArgs e)
        {
            bool show = PrecisionPanel.Visibility != Visibility.Visible;
            PrecisionPanel.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
            if (show) UpdatePrecisionButtons();
        }

        private void PrecOption_Click(object sender, RoutedEventArgs e)
        {
            var btn = sender as Button;
            if (btn == null) return;

            int value;
            if (!int.TryParse(btn.Tag as string, out value)) return;

            _decimals = value;
            AppState.SaveDecimals(value);
            PrecisionPanel.Visibility = Visibility.Collapsed;
            Tick();
        }

        private void UpdatePrecisionButtons()
        {
            foreach (object child in PrecisionRow.Children)
            {
                var btn = child as Button;
                if (btn == null) continue;

                int value;
                if (!int.TryParse(btn.Tag as string, out value)) continue;

                if (value == _decimals)
                {
                    btn.Background = new SolidColorBrush(Color.FromRgb(0xD9, 0xA4, 0x41));
                    btn.Foreground = new SolidColorBrush(Color.FromRgb(0x3A, 0x22, 0x05));
                }
                else
                {
                    btn.ClearValue(Control.BackgroundProperty);
                    btn.ClearValue(Control.ForegroundProperty);
                }
            }
        }

        private void Tick()
        {
            if (_busy) return;

            DateTime now = Now;
            DateTime recent = SpringFestival.RecentOnOrBefore(now);

            if (ForcedAwaiting || recent > _confirmed)
            {
                EnterAwaitingNewYear(recent);
                return;
            }

            LeaveAwaitingNewYear();

            DateTime last;
            DateTime next;
            int nextYear;
            double p;
            if (ForcedProgress.HasValue)
            {
                p = ForcedProgress.Value;
                SpringFestival.GetBounds(now, out last, out next, out _, out nextYear);
            }
            else
            {
                p = SpringFestival.Progress(now, out last, out next, out nextYear);
            }

            PercentValue.Text = FormatPercent(p);
            TempText.Text = (-18.0 * (1.0 - p)).ToString("0.0") + " ℃";

            TimeSpan left = next - now;
            if (left < TimeSpan.Zero) left = TimeSpan.Zero;
            CountdownText.Text = string.Format("距{0}年春节 {1} 天 {2} 时",
                SpringFestival.GanZhi(nextYear),
                (int)left.TotalDays,
                left.Hours);

            IceLayer.Height = Math.Max(0.0, PhotoArea.ActualHeight * (1.0 - p));
            UpdateIceOutline(IceLayer.Height);
            ThinBar.Width = Math.Max(0.0, BarHost.ActualWidth * p);

            if (p >= 0.995 && _finaleArmed)
            {
                _finaleArmed = false;
                PlayFinale();
            }
            else if (p < 0.5)
            {
                _finaleArmed = true;
            }
        }

        /// <summary>春节已到但用户还没点"开启新的一年"。</summary>
        private void EnterAwaitingNewYear(DateTime recent)
        {
            PercentValue.Text = FormatPercent(1.0);
            TempText.Text = "0.0 ℃";
            ThinBar.Width = Math.Max(0.0, BarHost.ActualWidth);
            CountdownText.Text = SpringFestival.GanZhi(recent.Year) + "年已至";

            if (_awaitingFor == recent) return;
            _awaitingFor = recent;

            IceLayer.BeginAnimation(HeightProperty, new DoubleAnimation(0, TimeSpan.FromSeconds(1.1))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseInOut }
            });

            ShowNewYearButton();
        }

        private void LeaveAwaitingNewYear()
        {
            if (!_awaitingFor.HasValue) return;
            _awaitingFor = null;

            NewYearBtn.Visibility = Visibility.Collapsed;
            NewYearBtn.IsEnabled = true;
            NewYearBtn.BeginAnimation(OpacityProperty, null);
            NewYearBtn.Opacity = 1;
            PromptScrim.BeginAnimation(OpacityProperty, new DoubleAnimation(1, 0, TimeSpan.FromSeconds(0.3)));

            IceLayer.BeginAnimation(HeightProperty, null);
            _lastOutlineHeight = -1;
        }

        private void ShowNewYearButton()
        {
            NewYearBtn.Visibility = Visibility.Visible;
            NewYearBtn.IsEnabled = true;
            NewYearBtn.Opacity = 0;

            var scale = new ScaleTransform(0.82, 0.82);
            NewYearBtn.RenderTransformOrigin = new Point(0.5, 0.5);
            NewYearBtn.RenderTransform = scale;

            var ease = new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.35 };
            NewYearBtn.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromSeconds(0.45)));
            scale.BeginAnimation(ScaleTransform.ScaleXProperty,
                new DoubleAnimation(0.82, 1.0, TimeSpan.FromSeconds(0.55)) { EasingFunction = ease });
            scale.BeginAnimation(ScaleTransform.ScaleYProperty,
                new DoubleAnimation(0.82, 1.0, TimeSpan.FromSeconds(0.55)) { EasingFunction = ease });

            PromptScrim.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromSeconds(0.5)));

            if (AutoClick && !_autoClicked)
            {
                _autoClicked = true;
                var auto = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1.6) };
                auto.Tick += (s, a) =>
                {
                    auto.Stop();
                    NewYearBtn_Click(null, null);
                };
                auto.Start();
            }
        }

        private void NewYearBtn_Click(object sender, RoutedEventArgs e)
        {
            if (_busy) return;
            _busy = true;

            NewYearBtn.IsEnabled = false;
            NewYearBtn.BeginAnimation(OpacityProperty, new DoubleAnimation(1, 0, TimeSpan.FromSeconds(0.25)));

            PlayCelebration();

            var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2.0) };
            timer.Tick += (s, a) =>
            {
                timer.Stop();

                _confirmed = SpringFestival.RecentOnOrBefore(Now);
                AppState.SaveConfirmedFestival(_confirmed);

                // 强制待跨年只生效一次，否则点完按钮下一轮 Tick 又会把界面推回去
                ForcedAwaiting = false;

                FxLayer.Children.Clear();
                FinaleGlow.BeginAnimation(OpacityProperty, null);
                FinaleGlow.Opacity = 0;

                NewYearBtn.Visibility = Visibility.Collapsed;
                NewYearBtn.BeginAnimation(OpacityProperty, null);
                PromptScrim.BeginAnimation(OpacityProperty, new DoubleAnimation(1, 0, TimeSpan.FromSeconds(0.35)));
                _awaitingFor = null;

                Refreeze();
            };
            timer.Start();
        }

        /// <summary>新的一年重新冻结，冰层从零长满整幅画面。</summary>
        private void Refreeze()
        {
            DateTime now = Now;
            DateTime last;
            DateTime next;
            int nextYear;
            double p = SpringFestival.Progress(now, out last, out next, out nextYear);

            PercentValue.Text = FormatPercent(p);
            TempText.Text = (-18.0 * (1.0 - p)).ToString("0.0") + " ℃";

            TimeSpan left = next - now;
            if (left < TimeSpan.Zero) left = TimeSpan.Zero;
            CountdownText.Text = string.Format("距{0}年春节 {1} 天 {2} 时",
                SpringFestival.GanZhi(nextYear),
                (int)left.TotalDays,
                left.Hours);

            ThinBar.Width = Math.Max(0.0, BarHost.ActualWidth * p);

            IceLayer.BeginAnimation(HeightProperty, null);
            IceLayer.Height = 0;
            _lastOutlineHeight = -1;

            double target = PhotoArea.ActualHeight * (1.0 - p);
            IceLayer.BeginAnimation(HeightProperty, new DoubleAnimation(target, TimeSpan.FromSeconds(1.5))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            });

            if (_refreezeHook != null) CompositionTarget.Rendering -= _refreezeHook;
            _refreezeHook = (s, a) => UpdateIceOutline(IceLayer.Height);
            CompositionTarget.Rendering += _refreezeHook;

            var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1.55) };
            timer.Tick += (s, a) =>
            {
                timer.Stop();
                if (_refreezeHook != null)
                {
                    CompositionTarget.Rendering -= _refreezeHook;
                    _refreezeHook = null;
                }
                IceLayer.BeginAnimation(HeightProperty, null);
                _lastOutlineHeight = -1;
                _busy = false;
                Tick();
            };
            timer.Start();
        }

        private void PlayCelebration()
        {
            TempText.Text = "0.0 ℃";

            FinaleGlow.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 0.62, TimeSpan.FromSeconds(0.55))
            {
                AutoReverse = true,
                RepeatBehavior = new RepeatBehavior(2),
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            });

            SpawnCharacters();
        }

        private void PlayFinale()
        {
            if (_busy) return;
            _busy = true;

            IceLayer.BeginAnimation(HeightProperty, new DoubleAnimation(0, TimeSpan.FromSeconds(1.3))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseInOut }
            });

            PlayCelebration();

            var restore = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3.0) };
            restore.Tick += (s, e) =>
            {
                restore.Stop();
                IceLayer.BeginAnimation(HeightProperty, null);
                FinaleGlow.BeginAnimation(OpacityProperty, null);
                FinaleGlow.Opacity = 0;
                FxLayer.Children.Clear();
                _lastOutlineHeight = -1;
                _busy = false;
                Tick();
            };
            restore.Start();
        }

        /// <summary>供命令行截图调试使用。</summary>
        public void PreviewFinale()
        {
            PlayFinale();
        }

        private void SpawnCharacters()
        {
            FxLayer.Children.Clear();

            string[] chars = { "恭", "喜", "发", "财" };
            double width = PhotoArea.ActualWidth > 0 ? PhotoArea.ActualWidth : 400;
            double height = PhotoArea.ActualHeight > 0 ? PhotoArea.ActualHeight : 580;
            double step = width / chars.Length;

            for (int i = 0; i < chars.Length; i++)
            {
                var text = new TextBlock
                {
                    Text = chars[i],
                    FontSize = 44,
                    FontWeight = FontWeights.Medium,
                    Foreground = new SolidColorBrush(Color.FromArgb(0xFF, 0xFF, 0xE1, 0x8A)),
                    Opacity = 0,
                    Effect = new DropShadowEffect
                    {
                        Color = Colors.Black,
                        BlurRadius = 9,
                        ShadowDepth = 0,
                        Opacity = 0.75
                    }
                };

                Canvas.SetLeft(text, step * i + step / 2 - 22);
                Canvas.SetTop(text, -70);
                FxLayer.Children.Add(text);

                double delay = i * 0.13;

                text.BeginAnimation(Canvas.TopProperty, new DoubleAnimation(-70, height + 60, TimeSpan.FromSeconds(2.0))
                {
                    BeginTime = TimeSpan.FromSeconds(delay),
                    EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseIn }
                });

                var fade = new DoubleAnimationUsingKeyFrames { BeginTime = TimeSpan.FromSeconds(delay) };
                fade.KeyFrames.Add(new LinearDoubleKeyFrame(0.0, KeyTime.FromTimeSpan(TimeSpan.Zero)));
                fade.KeyFrames.Add(new LinearDoubleKeyFrame(1.0, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(0.28))));
                fade.KeyFrames.Add(new LinearDoubleKeyFrame(1.0, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(1.35))));
                fade.KeyFrames.Add(new LinearDoubleKeyFrame(0.0, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(2.0))));
                text.BeginAnimation(OpacityProperty, fade);
            }
        }

        private double _lastOutlineHeight = -1;

        private static readonly double[] IceEdge =
        {
            0.00, 0.38, 0.66, 0.28, 0.52, 0.78, 0.34, 0.60, 0.22, 0.48,
            0.72, 0.30, 0.56, 0.86, 0.40, 0.64, 0.26, 0.54, 0.44, 0.00
        };

        /// <summary>
        /// 用一条参差的冰棱轮廓裁剪冰层，避免顶部出现水平直线。
        /// </summary>
        private void UpdateIceOutline(double height)
        {
            if (Math.Abs(height - _lastOutlineHeight) < 0.75) return;
            _lastOutlineHeight = height;

            double width = PhotoArea.ActualWidth;
            if (height <= 1.0 || width <= 1.0)
            {
                IceLayer.Clip = null;
                return;
            }

            double amplitude = Math.Min(11.0, height * 0.22);
            int last = IceEdge.Length - 1;

            var geo = new StreamGeometry();
            using (StreamGeometryContext ctx = geo.Open())
            {
                ctx.BeginFigure(new Point(0, height), true, true);
                ctx.LineTo(new Point(0, IceEdge[0] * amplitude), true, false);
                for (int i = 1; i <= last; i++)
                {
                    ctx.LineTo(new Point(width * i / last, IceEdge[i] * amplitude), true, false);
                }
                ctx.LineTo(new Point(width, height), true, false);
            }
            geo.Freeze();
            IceLayer.Clip = geo;
        }

        private void Root_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (PrecisionPanel.Visibility == Visibility.Visible)
            {
                PrecisionPanel.Visibility = Visibility.Collapsed;
                return;
            }

            if (e.ButtonState != MouseButtonState.Pressed) return;
            try { DragMove(); }
            catch (InvalidOperationException) { }
        }

        private void TempHit_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            e.Handled = true;
            if (e.ClickCount == 2) PlayFinale();
        }

        private void CloseBtn_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
