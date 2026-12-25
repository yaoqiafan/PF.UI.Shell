using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;
using System.Windows.Media;
using PF.UI.Shared.Tools.Interop;

namespace PF.UI.Controls
{
    /// <summary>
    ///     弹出层材质（3.0 新增，默认关闭）。
    ///     <para>
    ///         右键菜单、ToolTip、下拉框、子菜单等弹出层本身是独立的小窗口，开启后由系统合成器做亚克力模糊，
    ///         底色换成半透明的主题色；Growl 和 DialogOverlay 遮罩在窗口里面，拿不到“背后的模糊”，
    ///         改用半透明着色加一圈细高光描边。
    ///     </para>
    ///     <para>
    ///         远程桌面、Windows 关闭透明效果、软件渲染或系统不支持时自动保持实底（见 <see cref="WindowMaterial.IsTranslucencyAvailable" />）。
    ///         数据表格、输入框、PropertyGrid、内容卡片不受影响。
    ///     </para>
    ///     <para>
    ///         用法：<c>PopupMaterial.IsEnabled = true</c> 全局开启；单个控件可设 <c>pf:PopupMaterial.UseMaterial="True/False"</c> 覆盖全局开关。
    ///         系统模糊在弹出层窗口的整个矩形上生效，所以开启后弹出层去掉自绘阴影和圆角（方角）。
    ///     </para>
    /// </summary>
    public static class PopupMaterial
    {
        private sealed class SavedLook
        {
            public readonly List<FrameworkElement> Path = new();

            /// <summary>内容背后专门画阴影的空 Border，开启材质时隐藏。</summary>
            public readonly List<FrameworkElement> Shadows = new();
        }

        private static readonly ConditionalWeakTable<FrameworkElement, SavedLook> Saved = new();

        private static bool _isEnabled;
        private static bool _classHandlersRegistered;

        /// <summary>全局开关，默认关闭。</summary>
        public static bool IsEnabled
        {
            get => _isEnabled;
            set
            {
                if (_isEnabled == value) return;
                _isEnabled = value;
                if (value) RegisterClassHandlers();
                IsEnabledChanged?.Invoke(null, EventArgs.Empty);
            }
        }

        /// <summary>全局开关变化时触发（已经打开的 Growl、对话框遮罩据此更新）。</summary>
        public static event EventHandler IsEnabledChanged;

        /// <summary>弹出层底色浓度（0～1，默认 0.72）：叠在系统模糊上的主题区域色，越大越接近实底、文字越清楚。</summary>
        public static double TintOpacity { get; set; } = 0.72;

        /// <summary>当前环境能否用弹出层模糊（与窗口半透明的条件相同）。</summary>
        public static bool IsAvailable => WindowMaterial.IsTranslucencyAvailable;

        #region UseMaterial：单个控件覆盖全局开关

        /// <summary>弹出层是否使用半透明材质；null（默认）表示跟随全局设置。</summary>
        public static readonly DependencyProperty UseMaterialProperty = DependencyProperty.RegisterAttached(
            "UseMaterial", typeof(bool?), typeof(PopupMaterial),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.Inherits, OnUseMaterialChanged));

        public static void SetUseMaterial(DependencyObject element, bool? value) => element.SetValue(UseMaterialProperty, value);

        public static bool? GetUseMaterial(DependencyObject element) => (bool?) element.GetValue(UseMaterialProperty);

        private static void OnUseMaterialChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            // 有控件单独开启时，右键菜单和 ToolTip 也要能响应
            if (e.NewValue is true) RegisterClassHandlers();
        }

        #endregion

        #region IsActive：只读，模板据此切换底色和描边

        private static readonly DependencyPropertyKey IsActivePropertyKey = DependencyProperty.RegisterAttachedReadOnly(
            "IsActive", typeof(bool), typeof(PopupMaterial), new PropertyMetadata(false));

        public static readonly DependencyProperty IsActiveProperty = IsActivePropertyKey.DependencyProperty;

        public static bool GetIsActive(DependencyObject element) => (bool) element.GetValue(IsActiveProperty);

        internal static void SetIsActive(DependencyObject element, bool value)
        {
            if (value) element.SetValue(IsActivePropertyKey, true);
            else element.ClearValue(IsActivePropertyKey);
        }

        #endregion

        #region Attach：模板里的 Popup 打开时套用材质

        public static readonly DependencyProperty AttachProperty = DependencyProperty.RegisterAttached(
            "Attach", typeof(bool), typeof(PopupMaterial), new PropertyMetadata(false, OnAttachChanged));

        public static void SetAttach(DependencyObject element, bool value) => element.SetValue(AttachProperty, value);

        public static bool GetAttach(DependencyObject element) => (bool) element.GetValue(AttachProperty);

        private static void OnAttachChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is not Popup popup) return;
            popup.Opened -= Popup_Opened;
            if (e.NewValue is true) popup.Opened += Popup_Opened;
        }

        private static void Popup_Opened(object sender, EventArgs e)
        {
            if (sender is not Popup popup || popup.Child is not FrameworkElement child) return;
            var owner = popup.TemplatedParent as FrameworkElement ?? popup.PlacementTarget as FrameworkElement ?? popup;
            Update(owner, child);
        }

        #endregion

        /// <summary>按全局开关、控件覆盖和当前环境判断某个控件是否用材质。</summary>
        public static bool ShouldUse(DependencyObject element)
        {
            var local = element == null ? null : GetUseMaterial(element);
            return (local ?? _isEnabled) && IsAvailable;
        }

        private static void RegisterClassHandlers()
        {
            if (_classHandlersRegistered) return;
            _classHandlersRegistered = true;
            EventManager.RegisterClassHandler(typeof(ContextMenu), ContextMenu.OpenedEvent, new RoutedEventHandler(PopupControl_Opened));
            EventManager.RegisterClassHandler(typeof(ToolTip), ToolTip.OpenedEvent, new RoutedEventHandler(PopupControl_Opened));
        }

        private static void PopupControl_Opened(object sender, RoutedEventArgs e)
        {
            if (sender is not FrameworkElement control) return;
            // 右键菜单、ToolTip 的覆盖值可以写在控件本身，也可以写在它所属的元素上
            var owner = control switch
            {
                ContextMenu menu when GetUseMaterial(menu) == null && menu.PlacementTarget is FrameworkElement target => target,
                ToolTip tip when GetUseMaterial(tip) == null && tip.PlacementTarget is FrameworkElement target => target,
                _ => control
            };
            Update(owner, control);
        }

        /// <summary>弹出层窗口打开后调用：按需要套用或撤销材质。弹出层每次打开都会新建窗口，所以每次都要设置。</summary>
        private static void Update(DependencyObject owner, FrameworkElement child)
        {
            if (!ShouldUse(owner))
            {
                Restore(child);
                return;
            }

            if (PresentationSource.FromVisual(child) is not HwndSource source || source.Handle == IntPtr.Zero) return;

            var shadows = new List<FrameworkElement>();
            var path = FindSurfacePath(child, shadows);
            if (path == null)
            {
                return;
            }

            var surface = (Border) path[path.Count - 1];
            // 按浮层表面色着色（3.0：浮层与卡片分开，浅色白、深色 #282B2F）；老主题没有这个资源时退回 RegionColor
            var region = child.TryFindResource("FloatingSurfaceColor") is Color f ? f
                : child.TryFindResource("RegionColor") is Color c ? c : Colors.White;

            Restore(child);
            var saved = new SavedLook();
            foreach (var element in path)
            {
                saved.Path.Add(element);
                element.SetCurrentValue(FrameworkElement.MarginProperty, new Thickness(0));
                element.SetCurrentValue(UIElement.EffectProperty, null);
            }

            foreach (var shadow in shadows)
            {
                saved.Shadows.Add(shadow);
                shadow.SetCurrentValue(UIElement.VisibilityProperty, Visibility.Collapsed);
            }

            var tint = new SolidColorBrush(WindowMaterial.GetTintColor(region, TintOpacity));
            tint.Freeze();
            surface.SetCurrentValue(Border.BackgroundProperty, tint);
            surface.SetCurrentValue(Border.CornerRadiusProperty, new CornerRadius(0));
            Saved.Add(child, saved);

            // 底色已经由上面的半透明画刷给出，系统模糊只留极淡的着色
            WindowMaterial.SetAccent(source.Handle, InteropValues.ACCENTSTATE.ACCENT_ENABLE_ACRYLICBLURBEHIND,
                Color.FromArgb(0x10, region.R, region.G, region.B));
            SetIsActive(child, true);
        }

        private static void Restore(FrameworkElement child)
        {
            if (!Saved.TryGetValue(child, out var saved)) return;
            Saved.Remove(child);
            foreach (var element in saved.Path)
            {
                element.InvalidateProperty(FrameworkElement.MarginProperty);
                element.InvalidateProperty(UIElement.EffectProperty);
                if (element is Border border)
                {
                    border.InvalidateProperty(Border.BackgroundProperty);
                    border.InvalidateProperty(Border.CornerRadiusProperty);
                }
            }

            foreach (var shadow in saved.Shadows)
            {
                shadow.InvalidateProperty(UIElement.VisibilityProperty);
            }

            SetIsActive(child, false);
        }

        /// <summary>
        ///     从弹出层内容往下找第一个有底色的 Border（最多 4 层），返回沿途元素（含该 Border）。
        ///     沿途元素上的外边距和阴影是给自绘阴影留的位置，开启材质时一起去掉。
        ///     面板第一层是专门画阴影的空 Border 时跳过它，记到 <paramref name="shadows" />。
        /// </summary>
        private static List<FrameworkElement> FindSurfacePath(FrameworkElement root, List<FrameworkElement> shadows)
        {
            var path = new List<FrameworkElement>();
            DependencyObject current = root;
            for (var depth = 0; depth < 5 && current != null; depth++)
            {
                if (current is FrameworkElement fe)
                {
                    path.Add(fe);
                    if (fe is Border { Background: not null } border && border.Background is not SolidColorBrush { Color.A: 0 })
                    {
                        return path;
                    }
                }

                var count = VisualTreeHelper.GetChildrenCount(current);
                var next = count > 0 ? VisualTreeHelper.GetChild(current, 0) : null;
                if (count > 1 && next is Border { Child: null, Effect: not null } shadow)
                {
                    shadows.Add(shadow);
                    next = VisualTreeHelper.GetChild(current, 1);
                }

                current = next;
            }

            return null;
        }
    }
}
