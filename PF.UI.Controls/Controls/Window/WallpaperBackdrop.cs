using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using PF.UI.Shared.Tools;

namespace PF.UI.Controls
{
    /// <summary>
    ///     仿 Mica 窗口背景：不用系统模糊，读桌面壁纸自己画。做法和 Win11 的 Mica 一样（Mica 也只取壁纸，不模糊窗口后面的内容）：
    ///     <list type="number">
    ///         <item>套用时读一次壁纸，缩小到 256 px 宽再模糊一次，得到一张很小的静态图；</item>
    ///         <item>按窗口在屏幕上的位置取壁纸上对应的那一块做背景（拖动、缩放时只改取图范围，不重新处理图片）；</item>
    ///         <item>上面叠一层主题背景色（<see cref="TintOpacity" />），保证文字看得清。</item>
    ///     </list>
    ///     Win10 / Win11 都一样，不会因为系统模糊失效而发黑；远程桌面、软件渲染下也能用，开销只有套用时处理一次小图。
    ///     和系统 Mica 的区别：失去焦点后不变实色；壁纸是纯色或没有壁纸时就是一层主题色，和实底差不多。
    ///     切换主题、更换壁纸时自动更新；窗口关闭时自动退订。
    /// </summary>
    public sealed class WallpaperBackdrop
    {
        private const int SampleWidth = 256;
        private const double BlurRadius = 28;

        private readonly System.Windows.Window _window;
        private readonly ImageBrush _wallpaperBrush = new() { Stretch = Stretch.Fill, ViewboxUnits = BrushMappingMode.Absolute };
        private readonly SolidColorBrush _tintBrush = new();
        private readonly DrawingGroup _group = new();
        private readonly RectangleGeometry _full = new(new Rect(0, 0, 1, 1));
        private BitmapSource? _wallpaper;
        private Color _solidColor;
        private int _wallpaperStyle;
        private double _tintOpacity;
        private Action? _detach;

        private WallpaperBackdrop(System.Windows.Window window, double tintOpacity)
        {
            _window = window;
            _tintOpacity = Clamp(tintOpacity);
            Brush = new DrawingBrush(_group) { Stretch = Stretch.Fill };
        }

        /// <summary>窗口背景画刷（壁纸 + 主题色）。<see cref="Attach" /> 已把它设给窗口的 Background。</summary>
        public Brush Brush { get; }

        /// <summary>是否读到了壁纸图片（没有时用桌面背景色）。</summary>
        public bool HasWallpaper => _wallpaper != null;

        /// <summary>壁纸来源和处理后尺寸，供界面或日志显示。</summary>
        public string Description { get; private set; } = string.Empty;

        /// <summary>叠在壁纸上的主题背景色浓度（0～1）：越大越接近实底，文字越清楚。壁纸本身没有底色，建议 0.6 以上。</summary>
        public double TintOpacity
        {
            get => _tintOpacity;
            set
            {
                _tintOpacity = Clamp(value);
                UpdateTint();
            }
        }

        /// <summary>给窗口套上仿 Mica 背景（设置 Background；pf:Window 的标题栏改透明，让壁纸透出来）。</summary>
        public static WallpaperBackdrop Attach(System.Windows.Window window, double tintOpacity = 0.72)
        {
            if (window == null)
            {
                throw new ArgumentNullException(nameof(window));
            }

            var backdrop = new WallpaperBackdrop(window, tintOpacity);
            backdrop.LoadWallpaper();
            backdrop.UpdateTint();
            backdrop.RebuildDrawing();
            window.Background = backdrop.Brush;

            if (window is Window pfWindow)
            {
                pfWindow.NonClientAreaBackground = Brushes.Transparent;
            }

            EventHandler moved = (_, _) => backdrop.UpdateViewbox();
            SizeChangedEventHandler resized = (_, _) => backdrop.UpdateViewbox();
            window.SourceInitialized += moved;
            window.LocationChanged += moved;
            window.SizeChanged += resized;
            window.StateChanged += moved;
            backdrop.UpdateViewbox();

            EventHandler themeChanged = (_, _) => backdrop.UpdateTint();
            UserPreferenceChangedEventHandler preferenceChanged = (_, e) =>
            {
                // 换壁纸：重新读一次
                if (e.Category == UserPreferenceCategory.Desktop)
                {
                    window.Dispatcher.BeginInvoke(new Action(() =>
                    {
                        backdrop.LoadWallpaper();
                        backdrop.RebuildDrawing();
                        backdrop.UpdateViewbox();
                    }));
                }
            };
            ThemeManager.ThemeChanged += themeChanged;
            SystemEvents.UserPreferenceChanged += preferenceChanged;
            backdrop._detach = () =>
            {
                window.SourceInitialized -= moved;
                window.LocationChanged -= moved;
                window.SizeChanged -= resized;
                window.StateChanged -= moved;
                ThemeManager.ThemeChanged -= themeChanged;
                SystemEvents.UserPreferenceChanged -= preferenceChanged;
            };
            window.Closed += (_, _) => backdrop.Detach();

            return backdrop;
        }

        /// <summary>停止更新并退订事件（窗口关闭时自动调用）。换成别的背景前调用；窗口的 Background 由调用方自己设。</summary>
        public void Detach()
        {
            _detach?.Invoke();
            _detach = null;
        }

        private static double Clamp(double value) => Math.Max(0, Math.Min(1, value));

        private void RebuildDrawing()
        {
            _group.Children.Clear();
            _group.Children.Add(new GeometryDrawing(_wallpaper != null ? _wallpaperBrush : new SolidColorBrush(_solidColor), null, _full));
            _group.Children.Add(new GeometryDrawing(_tintBrush, null, _full));
        }

        private void UpdateTint()
        {
            var background = _window.TryFindResource("BackgroundColor") is Color c ? c : Colors.White;
            _tintBrush.Color = Color.FromArgb((byte) Math.Round(_tintOpacity * 255), background.R, background.G, background.B);
        }

        private void LoadWallpaper()
        {
            _wallpaper = null;
            _wallpaperStyle = 10;
            string? source = null;

            try
            {
                using var desktop = Registry.CurrentUser.OpenSubKey(@"Control Panel\Desktop");
                if (int.TryParse(desktop?.GetValue("WallpaperStyle") as string, out var style))
                {
                    _wallpaperStyle = style;
                }

                // 系统实际显示的是转码后的副本，原文件被删了也还在
                var transcoded = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    @"Microsoft\Windows\Themes\TranscodedWallpaper");
                var path = desktop?.GetValue("WallPaper") as string;
                source = File.Exists(transcoded) ? transcoded : !string.IsNullOrEmpty(path) && File.Exists(path) ? path : null;

                if (source != null)
                {
                    _wallpaper = Blur(Decode(source));
                }
            }
            catch
            {
                // 读不到壁纸（权限、格式）就用桌面背景色
                _wallpaper = null;
            }

            if (_wallpaper == null)
            {
                _solidColor = ReadDesktopColor();
                Description = $"没有壁纸图片，用桌面背景色 {_solidColor}";
            }
            else
            {
                _wallpaperBrush.ImageSource = _wallpaper;
                var name = source!.EndsWith("TranscodedWallpaper", StringComparison.OrdinalIgnoreCase) ? "系统当前壁纸" : source;
                Description = $"壁纸：{name}，处理后 {_wallpaper.PixelWidth}×{_wallpaper.PixelHeight}，填充方式 {_wallpaperStyle}";
            }
        }

        private static BitmapSource Decode(string path)
        {
            var image = new BitmapImage();
            image.BeginInit();
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.CreateOptions = BitmapCreateOptions.IgnoreColorProfile;
            image.DecodePixelWidth = SampleWidth;
            using (var stream = File.OpenRead(path))
            {
                image.StreamSource = stream;
                image.EndInit();
            }

            image.Freeze();
            return image;
        }

        /// <summary>小图上模糊一次（与 DialogOverlay 背景快照共用 BitmapBlur）。</summary>
        private static BitmapSource Blur(BitmapSource source) => BitmapBlur.Blur(source, BlurRadius);

        private static Color ReadDesktopColor()
        {
            try
            {
                using var colors = Registry.CurrentUser.OpenSubKey(@"Control Panel\Colors");
                var parts = (colors?.GetValue("Background") as string)?.Split(' ');
                if (parts is { Length: 3 })
                {
                    return Color.FromRgb(byte.Parse(parts[0]), byte.Parse(parts[1]), byte.Parse(parts[2]));
                }
            }
            catch
            {
                // 用默认色
            }

            return Colors.Black;
        }

        /// <summary>按窗口在所在显示器上的位置，算出壁纸上对应的那一块。</summary>
        private void UpdateViewbox()
        {
            if (_wallpaper == null)
            {
                return;
            }

            var hwnd = new WindowInteropHelper(_window).Handle;
            if (hwnd == IntPtr.Zero || !GetWindowRect(hwnd, out var win))
            {
                return;
            }

            var monitor = MonitorFromWindow(hwnd, 2 /* MONITOR_DEFAULTTONEAREST */);
            var info = new MONITORINFO { cbSize = Marshal.SizeOf<MONITORINFO>() };
            if (monitor == IntPtr.Zero || !GetMonitorInfo(monitor, ref info))
            {
                return;
            }

            // 跨所有显示器铺一张（Span = 22）时按虚拟屏幕算，否则每个显示器各铺一张
            var area = info.rcMonitor;
            if (_wallpaperStyle == 22)
            {
                area = new RECT
                {
                    Left = GetSystemMetrics(76), Top = GetSystemMetrics(77),
                    Right = GetSystemMetrics(76) + GetSystemMetrics(78), Bottom = GetSystemMetrics(77) + GetSystemMetrics(79)
                };
            }

            double areaW = area.Right - area.Left, areaH = area.Bottom - area.Top;
            if (areaW <= 0 || areaH <= 0)
            {
                return;     // 显示器正在切换，拿不到有效尺寸
            }

            double imgW = _wallpaper.PixelWidth, imgH = _wallpaper.PixelHeight;

            // 填充（10，默认）：等比放大铺满、居中裁切；拉伸（2）：直接拉满；其他方式按填充近似
            double scaleX, scaleY;
            if (_wallpaperStyle == 2)
            {
                scaleX = areaW / imgW;
                scaleY = areaH / imgH;
            }
            else
            {
                scaleX = scaleY = Math.Max(areaW / imgW, areaH / imgH);
            }

            var offsetX = (areaW - imgW * scaleX) / 2;
            var offsetY = (areaH - imgH * scaleY) / 2;

            var x = (win.Left - area.Left - offsetX) / scaleX;
            var y = (win.Top - area.Top - offsetY) / scaleY;
            var w = (win.Right - win.Left) / scaleX;
            var h = (win.Bottom - win.Top) / scaleY;
            _wallpaperBrush.Viewbox = new Rect(x, y, Math.Max(1, w), Math.Max(1, h));
        }

        #region Win32

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT
        {
            public int Left, Top, Right, Bottom;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct MONITORINFO
        {
            public int cbSize;
            public RECT rcMonitor;
            public RECT rcWork;
            public uint dwFlags;
        }

        [DllImport("user32.dll")]
        private static extern bool GetWindowRect(IntPtr hWnd, out RECT rect);

        [DllImport("user32.dll")]
        private static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint flags);

        [DllImport("user32.dll")]
        private static extern bool GetMonitorInfo(IntPtr monitor, ref MONITORINFO info);

        [DllImport("user32.dll")]
        private static extern int GetSystemMetrics(int index);

        #endregion
    }
}
