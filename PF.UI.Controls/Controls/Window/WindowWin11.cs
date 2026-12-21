using System;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shell;
using PF.UI.Shared.Tools;
using PF.UI.Shared.Tools.Interop;

namespace PF.UI.Controls
{
    /// <summary>Win11 窗口圆角偏好（DWMWA_WINDOW_CORNER_PREFERENCE）。</summary>
    public enum WindowCornerPreference
    {
        /// <summary>交给系统决定。</summary>
        Default = 0,

        /// <summary>直角。</summary>
        DoNotRound = 1,

        /// <summary>圆角（默认）。</summary>
        Round = 2,

        /// <summary>小圆角。</summary>
        RoundSmall = 3
    }

    /// <summary>Win11 系统背景材质（DWMWA_SYSTEMBACKDROP_TYPE）。</summary>
    public enum WindowBackdropType
    {
        /// <summary>不使用材质，实底背景（默认）。</summary>
        None = 1,

        /// <summary>Mica，适合主窗口。</summary>
        Mica = 2,

        /// <summary>Acrylic，适合临时弹出的窗口。</summary>
        Acrylic = 3,

        /// <summary>Mica Alt，适合带标签页的窗口。</summary>
        MicaAlt = 4
    }

    /// <summary>
    ///     pf:Window 的 Win11 能力：系统圆角、深色标题栏随主题、可选 Mica、可选 Snap Layout。
    ///     Win10 及更早系统、远程桌面、关闭 DWM 的经典主题下这些设置自动无效，不影响运行。
    /// </summary>
    public partial class Window
    {
        private const int HTMAXBUTTON = 9;
        private const int WM_NCMOUSELEAVE = 0x02A2;
        private const int WM_NCLBUTTONDOWN = 0x00A1;
        private const int WM_NCLBUTTONUP = 0x00A2;

        private FrameworkElement _buttonMax;
        private FrameworkElement _buttonRestore;
        private bool _maxButtonPressed;
        private bool _subscribedThemeChanged;
        private bool _backdropActive;

        private static readonly Version OsVersion = Environment.OSVersion.Version;

        /// <summary>Win11（build 22000 起）。</summary>
        private static bool IsWindows11 => OsVersion.Major >= 10 && OsVersion.Build >= 22000;

        /// <summary>系统背景材质需要 Win11 22H2（build 22621）起。</summary>
        private static bool SupportsSystemBackdrop => OsVersion.Major >= 10 && OsVersion.Build >= 22621;

        #region 依赖属性

        public static readonly DependencyProperty CornerPreferenceProperty = DependencyProperty.Register(
            nameof(CornerPreference), typeof(WindowCornerPreference), typeof(Window),
            new PropertyMetadata(WindowCornerPreference.Round, OnWin11PropertyChanged));

        /// <summary>Win11 窗口圆角，默认圆角；设为 DoNotRound 可改回直角。</summary>
        public WindowCornerPreference CornerPreference
        {
            get => (WindowCornerPreference) GetValue(CornerPreferenceProperty);
            set => SetValue(CornerPreferenceProperty, value);
        }

        public static readonly DependencyProperty UseDarkTitleBarProperty = DependencyProperty.Register(
            nameof(UseDarkTitleBar), typeof(bool?), typeof(Window),
            new PropertyMetadata(null, OnWin11PropertyChanged));

        /// <summary>
        ///     深色标题栏。默认 null 表示跟随主题（按当前色板的 BackgroundColor 判断，主题切换时自动更新）；
        ///     true / false 为固定。标题栏由 pf:Window 自绘，这项实际影响 DWM 的 1 px 描边和 Alt+Space 系统菜单。
        /// </summary>
        public bool? UseDarkTitleBar
        {
            get => (bool?) GetValue(UseDarkTitleBarProperty);
            set => SetValue(UseDarkTitleBarProperty, value);
        }

        public static readonly DependencyProperty BackdropTypeProperty = DependencyProperty.Register(
            nameof(BackdropType), typeof(WindowBackdropType), typeof(Window),
            new PropertyMetadata(WindowBackdropType.None, OnWin11PropertyChanged));

        /// <summary>
        ///     Win11 系统背景材质，默认 None。开启后窗口背景改为透明，需要 Win11 22H2 起；
        ///     页面上的实底控件会挡住材质，按需把外层容器的背景设为透明或半透明。
        /// </summary>
        public WindowBackdropType BackdropType
        {
            get => (WindowBackdropType) GetValue(BackdropTypeProperty);
            set => SetValue(BackdropTypeProperty, value);
        }

        public static readonly DependencyProperty IsSnapLayoutEnabledProperty = DependencyProperty.Register(
            nameof(IsSnapLayoutEnabled), typeof(bool), typeof(Window),
            new PropertyMetadata(false, OnIsSnapLayoutEnabledChanged));

        /// <summary>
        ///     Win11 鼠标悬停最大化按钮时弹出 Snap Layout（贴靠布局）。默认关闭：
        ///     开启后最大化按钮的点击和悬停改由窗口消息处理，需在 Win11 机器上确认效果后再用。
        /// </summary>
        public bool IsSnapLayoutEnabled
        {
            get => (bool) GetValue(IsSnapLayoutEnabledProperty);
            set => SetValue(IsSnapLayoutEnabledProperty, value);
        }

        private static readonly DependencyPropertyKey IsMaxButtonHoveredPropertyKey = DependencyProperty.RegisterReadOnly(
            nameof(IsMaxButtonHovered), typeof(bool), typeof(Window), new PropertyMetadata(false));

        public static readonly DependencyProperty IsMaxButtonHoveredProperty = IsMaxButtonHoveredPropertyKey.DependencyProperty;

        /// <summary>Snap Layout 开启时最大化 / 还原按钮是否处于悬停（供模板触发器使用）。</summary>
        public bool IsMaxButtonHovered => (bool) GetValue(IsMaxButtonHoveredProperty);

        #endregion

        /// <summary>
        ///     按当前主题重新设置深色标题栏。用 ThemeManager 切换主题时会自动调用；
        ///     仍用旧写法替换色板的程序，换完后可对已打开的窗口调用一次。
        /// </summary>
        public void RefreshTitleBarTheme() => ApplyDarkTitleBar(GetHandle());

        private static void OnWin11PropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is Window window)
            {
                window.ApplyWin11Attributes();
            }
        }

        private static void OnIsSnapLayoutEnabledChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is Window window && e.NewValue is false)
            {
                window.SetMaxButtonHovered(false);
            }
        }

        private IntPtr GetHandle() => new WindowInteropHelper(this).Handle;

        /// <summary>在 OnSourceInitialized 中调用。</summary>
        private void InitWin11()
        {
            ApplyWin11Attributes();

            if (!_subscribedThemeChanged)
            {
                _subscribedThemeChanged = true;
                ThemeManager.ThemeChanged += ThemeManager_ThemeChanged;
                Closed += (_, _) =>
                {
                    ThemeManager.ThemeChanged -= ThemeManager_ThemeChanged;
                    _subscribedThemeChanged = false;
                };
            }
        }

        private void ThemeManager_ThemeChanged(object sender, EventArgs e)
        {
            if (UseDarkTitleBar == null)
            {
                ApplyDarkTitleBar(GetHandle());
            }
        }

        private void ApplyWin11Attributes()
        {
            var hwnd = GetHandle();
            if (hwnd == IntPtr.Zero)
            {
                return;
            }

            ApplyDarkTitleBar(hwnd);

            if (IsWindows11)
            {
                var corner = (int) CornerPreference;
                InteropMethods.DwmSetWindowAttribute(hwnd, InteropValues.DwmWindowAttribute.DWMWA_WINDOW_CORNER_PREFERENCE,
                    corner, sizeof(int));
            }

            ApplyBackdrop(hwnd);
        }

        private void ApplyDarkTitleBar(IntPtr hwnd)
        {
            if (hwnd == IntPtr.Zero || OsVersion.Major < 10 || OsVersion.Build < 17763)
            {
                return;
            }

            var dark = UseDarkTitleBar ?? ThemeManager.IsDarkBackground(this);
            var value = dark ? 1 : 0;

            // 先用 20（Win10 20H1 起），失败再试 19（Win10 1809～1909）
            if (InteropMethods.DwmSetWindowAttribute(hwnd, InteropValues.DwmWindowAttribute.DWMWA_USE_IMMERSIVE_DARK_MODE,
                    value, sizeof(int)) != 0)
            {
                InteropMethods.DwmSetWindowAttribute(hwnd,
                    InteropValues.DwmWindowAttribute.DWMWA_USE_IMMERSIVE_DARK_MODE_BEFORE_20H1, value, sizeof(int));
            }
        }

        private void ApplyBackdrop(IntPtr hwnd)
        {
            if (!SupportsSystemBackdrop)
            {
                return;
            }

            var useBackdrop = BackdropType != WindowBackdropType.None;
            if (!useBackdrop && !_backdropActive)
            {
                return;
            }

            var chrome = WindowChrome.GetWindowChrome(this);
            var source = HwndSource.FromHwnd(hwnd);

            if (useBackdrop)
            {
                // 材质要透过客户区显示：玻璃框扩展到整个窗口，合成背景和窗口背景改透明
                if (chrome != null)
                {
                    chrome.GlassFrameThickness = new Thickness(-1);
                }

                if (source?.CompositionTarget != null)
                {
                    source.CompositionTarget.BackgroundColor = Colors.Transparent;
                }

                SetCurrentValue(BackgroundProperty, Brushes.Transparent);
                _backdropActive = true;
            }
            else
            {
                if (chrome != null)
                {
                    chrome.GlassFrameThickness = new Thickness(0, 0, 0, 1);
                }

                InvalidateProperty(BackgroundProperty);
                _backdropActive = false;
            }

            var type = (int) BackdropType;
            InteropMethods.DwmSetWindowAttribute(hwnd, InteropValues.DwmWindowAttribute.DWMWA_SYSTEMBACKDROP_TYPE,
                type, sizeof(int));
        }

        #region Snap Layout

        private void FindCaptionButtons()
        {
            _buttonMax = GetTemplateChild("ButtonMax") as FrameworkElement;
            _buttonRestore = GetTemplateChild("ButtonRestore") as FrameworkElement;
        }

        /// <summary>处理 Snap Layout 相关消息，返回 true 表示已处理。</summary>
        private bool HandleSnapLayoutMessage(int msg, IntPtr wparam, IntPtr lparam, ref IntPtr result)
        {
            if (!IsSnapLayoutEnabled || !IsWindows11)
            {
                return false;
            }

            switch (msg)
            {
                case InteropValues.WM_NCHITTEST:
                    if (IsOverMaxButton(lparam))
                    {
                        SetMaxButtonHovered(true);
                        result = new IntPtr(HTMAXBUTTON);
                        return true;
                    }

                    SetMaxButtonHovered(false);
                    return false;

                case WM_NCLBUTTONDOWN:
                    if (wparam.ToInt64() == HTMAXBUTTON)
                    {
                        _maxButtonPressed = true;
                        return true;
                    }

                    return false;

                case WM_NCLBUTTONUP:
                    if (wparam.ToInt64() == HTMAXBUTTON)
                    {
                        if (_maxButtonPressed)
                        {
                            _maxButtonPressed = false;
                            WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
                        }

                        return true;
                    }

                    _maxButtonPressed = false;
                    return false;

                case WM_NCMOUSELEAVE:
                    _maxButtonPressed = false;
                    SetMaxButtonHovered(false);
                    return false;
            }

            return false;
        }

        private bool IsOverMaxButton(IntPtr lparam)
        {
            var button = _buttonMax is { IsVisible: true } ? _buttonMax
                : _buttonRestore is { IsVisible: true } ? _buttonRestore
                : null;

            if (button == null || PresentationSource.FromVisual(button) == null)
            {
                return false;
            }

            var value = lparam.ToInt64();
            var x = (short) (value & 0xFFFF);
            var y = (short) ((value >> 16) & 0xFFFF);

            try
            {
                var point = button.PointFromScreen(new Point(x, y));
                return point.X >= 0 && point.Y >= 0 && point.X < button.ActualWidth && point.Y < button.ActualHeight;
            }
            catch (InvalidOperationException)
            {
                return false;
            }
        }

        private void SetMaxButtonHovered(bool hovered)
        {
            if (IsMaxButtonHovered != hovered)
            {
                SetValue(IsMaxButtonHoveredPropertyKey, hovered);
            }
        }

        #endregion
    }
}
