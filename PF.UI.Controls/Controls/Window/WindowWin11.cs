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

    /// <summary>
    ///     窗口半透明材质。Win11 22H2+ 用系统材质（DWMWA_SYSTEMBACKDROP_TYPE）；
    ///     Win10 1809+ 和 Win11 21H2 上，Mica / Acrylic / MicaAlt 都换成系统亚克力模糊（方角）。
    /// </summary>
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

        private static readonly DependencyPropertyKey FrameCornerRadiusPropertyKey = DependencyProperty.RegisterReadOnly(
            nameof(FrameCornerRadius), typeof(CornerRadius), typeof(Window), new PropertyMetadata(default(CornerRadius)));

        public static readonly DependencyProperty FrameCornerRadiusProperty = FrameCornerRadiusPropertyKey.DependencyProperty;

        /// <summary>
        ///     系统此刻给窗口裁的圆角半径（3.1），模板沿它画边框，四角的线才不会被切断。
        ///     最大化、全屏、贴边分屏、DoNotRound、Win10 时系统不裁圆角，为 0。
        /// </summary>
        public CornerRadius FrameCornerRadius => (CornerRadius) GetValue(FrameCornerRadiusProperty);

        private static readonly DependencyPropertyKey InnerFrameCornerRadiusPropertyKey = DependencyProperty.RegisterReadOnly(
            nameof(InnerFrameCornerRadius), typeof(CornerRadius), typeof(Window), new PropertyMetadata(default(CornerRadius)));

        public static readonly DependencyProperty InnerFrameCornerRadiusProperty = InnerFrameCornerRadiusPropertyKey.DependencyProperty;

        /// <summary>紧贴窗口边框内侧再画一圈线时用的圆角半径（3.1）= FrameCornerRadius 减去边框宽度。</summary>
        public CornerRadius InnerFrameCornerRadius => (CornerRadius) GetValue(InnerFrameCornerRadiusProperty);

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
        ///     半透明材质，默认 None。开启后窗口背景换成材质 + MaterialOpacity 浓度的主题背景色：
        ///     Win11 22H2+ 用系统材质，Win10 1809+ 用系统亚克力模糊；不支持或远程桌面、关闭透明效果时自动回到实底。
        ///     页面上的实底控件会挡住材质，按需把外层容器的背景设为透明或半透明。
        /// </summary>
        public WindowBackdropType BackdropType
        {
            get => (WindowBackdropType) GetValue(BackdropTypeProperty);
            set => SetValue(BackdropTypeProperty, value);
        }

        public static readonly DependencyProperty MaterialOpacityProperty = DependencyProperty.Register(
            nameof(MaterialOpacity), typeof(double), typeof(Window),
            new PropertyMetadata(0.3, OnWin11PropertyChanged), v => v is double d && d >= 0 && d <= 1);

        /// <summary>
        ///     半透明材质上叠的主题背景色浓度（0～1，默认 0.3）：越大越不透明、文字越清楚，0 为只用系统材质本身的着色。
        ///     BackdropType 不为 None 时生效；Win11 22H2+ 用系统材质，Win10 1809+ 用系统模糊（方角，系统模糊本身没有底色，
        ///     着色按 0.3 + 0.7 × 浓度 计算，保证文字看得清）；远程桌面、关闭透明效果、软件渲染时自动回到实底。
        /// </summary>
        public double MaterialOpacity
        {
            get => (double) GetValue(MaterialOpacityProperty);
            set => SetValue(MaterialOpacityProperty, value);
        }

        private static readonly DependencyPropertyKey IsMaterialActivePropertyKey = DependencyProperty.RegisterReadOnly(
            nameof(IsMaterialActive), typeof(bool), typeof(Window),
            new PropertyMetadata(false, (d, _) => ((Window) d).UpdateMaterialFrame()));

        public static readonly DependencyProperty IsMaterialActiveProperty = IsMaterialActivePropertyKey.DependencyProperty;

        /// <summary>
        ///     当前是否真的在用半透明材质（系统不支持或回退到实底时为 false）。模板用它把窗口底色换成材质着色。
        ///     材质可能在运行中被系统收回或恢复（关闭透明效果、远程桌面）：在窗口内容上把背景改透明的程序，
        ///     要跟着这个属性变（如 DependencyPropertyDescriptor.AddValueChanged），材质没了就恢复实底，否则透明处显示成黑色。
        /// </summary>
        public bool IsMaterialActive => (bool) GetValue(IsMaterialActiveProperty);

        /// <summary>
        ///     Win11 由系统给窗口画圆角边框和阴影：材质生效时去掉模板里的 1px 方形描边，否则四角会被系统圆角切掉、
        ///     主题色描边在半透明底上也很显眼。Win10 系统模糊是方角、没有系统边框，保留描边。
        ///     设的是模板里 WindowRoot 的本地值，清除后回到模板绑定的 BorderThickness；自定义模板没有 WindowRoot 时不处理。
        /// </summary>
        private void UpdateMaterialFrame()
        {
            if (GetTemplateChild("WindowRoot") is not System.Windows.Controls.Border root)
            {
                return;
            }

            if (IsMaterialActive && IsWindows11)
            {
                root.BorderThickness = new Thickness(0);
            }
            else
            {
                root.ClearValue(System.Windows.Controls.Border.BorderThicknessProperty);
            }
        }

        private static readonly DependencyPropertyKey MaterialTintBrushPropertyKey = DependencyProperty.RegisterReadOnly(
            nameof(MaterialTintBrush), typeof(Brush), typeof(Window), new PropertyMetadata(Brushes.Transparent));

        public static readonly DependencyProperty MaterialTintBrushProperty = MaterialTintBrushPropertyKey.DependencyProperty;

        /// <summary>材质生效时模板用的窗口底色（主题背景色 × MaterialOpacity；Win10 系统模糊时由系统着色，这里为透明）。</summary>
        public Brush MaterialTintBrush => (Brush) GetValue(MaterialTintBrushProperty);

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

            if (_backdropActive)
            {
                ApplyBackdrop(GetHandle());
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

            UpdateFrameCornerRadius(hwnd);

            ApplyBackdrop(hwnd);
        }

        /// <summary>窗口是否处于贴边分屏（此时系统不裁圆角）。</summary>
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        [return: System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.Bool)]
        private static extern bool IsWindowArranged(IntPtr hwnd);

        /// <summary>窗口位置 / 状态变化后重新判断系统有没有裁圆角。</summary>
        private void UpdateFrameCornerRadius(IntPtr hwnd)
        {
            const int wsMaximize = 0x01000000;
            var radius = 0d;
            if (IsWindows11 && hwnd != IntPtr.Zero && !AllowsTransparency
                && CornerPreference != WindowCornerPreference.DoNotRound
                && (InteropMethods.GetWindowLong(hwnd, InteropValues.GWL.STYLE) & wsMaximize) == 0
                && !IsWindowArranged(hwnd))
            {
                radius = CornerPreference == WindowCornerPreference.RoundSmall ? 4 : 8;
            }

            var outer = new CornerRadius(radius);
            var inner = new CornerRadius(Math.Max(0, radius - BorderThickness.Left));
            if (outer != FrameCornerRadius)
            {
                SetValue(FrameCornerRadiusPropertyKey, outer);
            }

            if (inner != InnerFrameCornerRadius)
            {
                SetValue(InnerFrameCornerRadiusPropertyKey, inner);
            }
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

        private enum MaterialKind
        {
            None,

            /// <summary>Win11 22H2+ 系统背景材质。</summary>
            System,

            /// <summary>Win10 / Win11 21H2 窗口合成属性的亚克力模糊。</summary>
            Accent
        }

        private MaterialKind _activeMaterial;
        private bool _subscribedUserPreference;

        private MaterialKind ResolveMaterial()
        {
            if (BackdropType == WindowBackdropType.None || !WindowMaterial.IsTranslucencyAvailable)
            {
                return MaterialKind.None;
            }

            if (WindowMaterial.SupportsSystemBackdrop)
            {
                return MaterialKind.System;
            }

            return WindowMaterial.SupportsAccentAcrylic ? MaterialKind.Accent : MaterialKind.None;
        }

        private Color GetThemeBackgroundColor()
            => TryFindResource("BackgroundColor") is Color c ? c : (ThemeManager.IsDark ? Color.FromRgb(0x18, 0x1A, 0x1D) : Colors.White);

        private Color GetMaterialTint() => WindowMaterial.GetTintColor(GetThemeBackgroundColor(), MaterialOpacity);

        private Color GetAccentTint() => WindowMaterial.GetTintColor(GetThemeBackgroundColor(), 0.3 + 0.7 * MaterialOpacity);

        private void ApplyBackdrop(IntPtr hwnd)
        {
            var kind = ResolveMaterial();
            if (kind == MaterialKind.None && !_backdropActive)
            {
                return;
            }

            var chrome = WindowChrome.GetWindowChrome(this);
            var source = HwndSource.FromHwnd(hwnd);

            if (_activeMaterial == MaterialKind.Accent && kind != MaterialKind.Accent)
            {
                WindowMaterial.SetAccent(hwnd, InteropValues.ACCENTSTATE.ACCENT_DISABLED, Colors.Transparent);
            }

            if (kind != MaterialKind.None)
            {
                // 材质要透过客户区显示：玻璃框扩展到整个窗口，合成背景改透明
                if (chrome != null)
                {
                    chrome.GlassFrameThickness = new Thickness(-1);
                }

                if (source?.CompositionTarget != null)
                {
                    source.CompositionTarget.BackgroundColor = Colors.Transparent;
                }

                // 不改 Background（下游常在窗口上直接设背景，SetCurrentValue 会被资源刷新冲掉），
                // 由模板在 IsMaterialActive 时把窗口底色换成 MaterialTintBrush、标题栏改透明
                if (kind == MaterialKind.System)
                {
                    // 系统材质自带一层着色，再叠一层主题背景色（MaterialOpacity）
                    var brush = new SolidColorBrush(GetMaterialTint());
                    brush.Freeze();
                    SetValue(MaterialTintBrushPropertyKey, brush);
                }
                else
                {
                    // Win10 系统模糊没有底色，着色由系统画：0.3 + 0.7 × 浓度
                    SetValue(MaterialTintBrushPropertyKey, Brushes.Transparent);
                    WindowMaterial.SetAccent(hwnd, InteropValues.ACCENTSTATE.ACCENT_ENABLE_ACRYLICBLURBEHIND, GetAccentTint());
                }

                _backdropActive = true;
                SetValue(IsMaterialActivePropertyKey, true);
                SubscribeUserPreference();
            }
            else
            {
                if (chrome != null)
                {
                    chrome.GlassFrameThickness = new Thickness(0, 0, 0, 1);
                }

                _backdropActive = false;
                SetValue(IsMaterialActivePropertyKey, false);
            }

            _activeMaterial = kind;
            UpdateNativeCaptionButtons(hwnd, kind != MaterialKind.None);

            if (WindowMaterial.SupportsSystemBackdrop)
            {
                var type = kind == MaterialKind.System ? (int) BackdropType : (int) WindowBackdropType.None;
                InteropMethods.DwmSetWindowAttribute(hwnd, InteropValues.DwmWindowAttribute.DWMWA_SYSTEMBACKDROP_TYPE,
                    type, sizeof(int));
            }
        }

        private const int WS_SYSMENU = 0x00080000;
        private bool _sysMenuRemoved;

        /// <summary>
        ///     玻璃框扩展到整个窗口后，系统会在右上角画自己的最小化 / 最大化 / 关闭按钮；标题栏透明时它们从自绘按钮下面透出来，
        ///     看起来像重影。材质生效时去掉 WS_SYSMENU 让系统不画这组按钮，材质关闭时恢复。
        ///     自绘按钮、Alt+F4、标题栏图标的系统菜单（ShowSystemMenuCommand）不受影响；Alt+空格不再弹出系统菜单。
        ///     WindowStyle 为 None 时 WPF 本来就不带 WS_SYSMENU，恢复时也不加。
        /// </summary>
        private void UpdateNativeCaptionButtons(IntPtr hwnd, bool hide)
        {
            if (hwnd == IntPtr.Zero || hide == _sysMenuRemoved)
            {
                return;
            }

            // 先改标记：恢复时 WM_STYLECHANGING 拦截不能再把 WS_SYSMENU 去掉
            _sysMenuRemoved = hide;
            var style = InteropMethods.GetWindowLong(hwnd, InteropValues.GWL.STYLE);
            var newStyle = hide ? style & ~WS_SYSMENU
                : WindowStyle == WindowStyle.None ? style : style | WS_SYSMENU;
            if (newStyle == style)
            {
                return;
            }

            InteropMethods.SetWindowLong(hwnd, InteropValues.GWL.STYLE, newStyle);

            // 通知系统重新计算边框，按钮立即消失 / 出现（NOSIZE | NOMOVE | NOZORDER | NOACTIVATE | FRAMECHANGED）
            InteropMethods.SetWindowPos(hwnd, IntPtr.Zero, 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0004 | 0x0010 | 0x0020);
        }

        private const int WM_STYLECHANGING = 0x007C;

        /// <summary>WPF 改 WindowStyle（如全屏切换）时会重新算样式、把 WS_SYSMENU 加回来：材质生效期间拦下。</summary>
        private void HandleStyleChanging(int msg, IntPtr wparam, IntPtr lparam)
        {
            if (msg != WM_STYLECHANGING || !_sysMenuRemoved || wparam.ToInt64() != (int) InteropValues.GWL.STYLE)
            {
                return;
            }

            // STYLESTRUCT { DWORD styleOld; DWORD styleNew; }
            var styleNew = System.Runtime.InteropServices.Marshal.ReadInt32(lparam, 4);
            if ((styleNew & WS_SYSMENU) != 0)
            {
                System.Runtime.InteropServices.Marshal.WriteInt32(lparam, 4, styleNew & ~WS_SYSMENU);
            }
        }

        /// <summary>Win10 1903 起拖动亚克力窗口会卡顿：拖动期间临时换成普通模糊。</summary>
        private void HandleMaterialMoveMessage(IntPtr hwnd, int msg)
        {
            if (_activeMaterial != MaterialKind.Accent)
            {
                return;
            }

            switch (msg)
            {
                case InteropValues.WM_ENTERSIZEMOVE:
                    WindowMaterial.SetAccent(hwnd, InteropValues.ACCENTSTATE.ACCENT_ENABLE_BLURBEHIND, GetAccentTint());
                    break;
                case InteropValues.WM_EXITSIZEMOVE:
                    WindowMaterial.SetAccent(hwnd, InteropValues.ACCENTSTATE.ACCENT_ENABLE_ACRYLICBLURBEHIND, GetAccentTint());
                    break;
            }
        }

        /// <summary>透明效果开关、远程桌面切换时重新判断材质，不支持就回到实底。</summary>
        private void SubscribeUserPreference()
        {
            if (_subscribedUserPreference)
            {
                return;
            }

            _subscribedUserPreference = true;
            Microsoft.Win32.SystemEvents.UserPreferenceChanged += SystemEvents_UserPreferenceChanged;
            Microsoft.Win32.SystemEvents.SessionSwitch += SystemEvents_SessionSwitch;
            Closed += (_, _) =>
            {
                Microsoft.Win32.SystemEvents.UserPreferenceChanged -= SystemEvents_UserPreferenceChanged;
                Microsoft.Win32.SystemEvents.SessionSwitch -= SystemEvents_SessionSwitch;
                _subscribedUserPreference = false;
            };
        }

        // 远程桌面连上 / 断开
        private void SystemEvents_SessionSwitch(object sender, Microsoft.Win32.SessionSwitchEventArgs e) =>
            Dispatcher.BeginInvoke(new Action(() => ApplyBackdrop(GetHandle())));

        private void SystemEvents_UserPreferenceChanged(object sender, Microsoft.Win32.UserPreferenceChangedEventArgs e)
        {
            if (e.Category != Microsoft.Win32.UserPreferenceCategory.General)
            {
                return;
            }

            Dispatcher.BeginInvoke(new Action(() => ApplyBackdrop(GetHandle())));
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
