using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Media;
using Microsoft.Win32;
using PF.UI.Shared.Data;
using PF.UI.Shared.Tools.Helper;
// .NET 9 起 WPF 自带 System.Windows.ThemeMode，与本库同名，net10 目标下需显式指定
using ThemeMode = PF.UI.Shared.Data.ThemeMode;

namespace PF.UI.Shared.Tools;

/// <summary>
///     主题管理：深浅主题（<see cref="ThemeMode"/>）与界面风格（<see cref="UIStyle"/>）互相独立，共四份色板
///     （Colors/Default、Dark、FlatDefault、FlatDark）。切换时只替换色板字典，不重载 Themes/Default.xaml；
///     色板里的画刷颜色写死并冻结，样式里的 {DynamicResource XxxBrush} 原地更新。
/// </summary>
/// <remarks>
///     <para>
///         下游 App.xaml 原有的两层 MergedDictionaries 写法照常可用，不必迁移：ApplyTheme 会在资源里找到
///         已合并的色板字典并原地替换；找不到时把色板插到最前面。
///     </para>
///     <para>
///         用法：<c>ThemeManager.ApplyTheme(ThemeMode.Dark);</c>，跟随系统：<c>ThemeManager.ApplyTheme(ThemeMode.System);</c>。
///         界面风格：<c>ThemeManager.ApplyStyle(UIStyle.Flat);</c>。
///         品牌主色：<c>ThemeManager.ApplyAccent(Color.FromRgb(0x16, 0x77, 0xFF));</c>，传 null 恢复默认的绿色。
///         界面密度：<c>ThemeManager.ApplyDensity(UIDensity.Touch);</c>。
///         控件质感：<c>ThemeManager.ApplyMaterial(UIMaterial.LiquidGlass);</c>。
///         pf:Window 会订阅 <see cref="ThemeChanged"/>，同步 Win11 深色标题栏。
///     </para>
/// </remarks>
public static class ThemeManager
{
    private const string PalettePathLight = "Colors/Default.xaml";
    private const string PalettePathDark = "Colors/Dark.xaml";
    private const string PalettePathFlatLight = "Colors/FlatDefault.xaml";
    private const string PalettePathFlatDark = "Colors/FlatDark.xaml";
    private const string PaletteUriFormat = "pack://application:,,,/PF.UI.Resources;component/{0}";

    private static bool _isFollowingSystem;

    /// <summary>最近一次 <see cref="ApplyTheme(ThemeMode, ResourceDictionary)"/> 传入的模式。</summary>
    public static ThemeMode Mode { get; private set; } = ThemeMode.Light;

    /// <summary>当前实际使用的是否为深色色板（<see cref="ThemeMode.System"/> 时按系统设置算）。</summary>
    public static bool IsDark { get; private set; }

    /// <summary>当前界面风格，默认 <see cref="UIStyle.Emboss"/>。</summary>
    public static UIStyle Style { get; private set; } = UIStyle.Emboss;

    /// <summary>当前的品牌主色；null 表示用色板自带的绿色。</summary>
    public static Color? Accent { get; private set; }

    /// <summary>当前的界面密度。</summary>
    public static UIDensity Density { get; private set; } = UIDensity.Standard;

    /// <summary>当前的控件质感，默认 <see cref="UIMaterial.Standard"/>。</summary>
    public static UIMaterial Material { get; private set; } = UIMaterial.Standard;

    /// <summary>供 XAML 触发器绑定界面风格：<c>{Binding IsFlat, Source={x:Static tools:ThemeManager.State}}</c>。</summary>
    public static ThemeState State { get; } = new();

    /// <summary>色板替换完成后触发（在 UI 线程上），深浅主题、界面风格和品牌主色变化都会触发。</summary>
    public static event EventHandler ThemeChanged;

    /// <summary>
    ///     应用主题。<paramref name="resources"/> 默认是 Application.Current.Resources。
    /// </summary>
    public static void ApplyTheme(ThemeMode mode, ResourceDictionary resources = null)
    {
        DetectCurrentPalette(resources);
        Mode = mode;
        SetFollowingSystem(mode == ThemeMode.System);

        var dark = mode switch
        {
            ThemeMode.Dark => true,
            ThemeMode.System => !IsSystemInLightMode(),
            _ => false
        };

        ApplyPalette(dark, resources);
    }

    /// <summary>
    ///     兼容原有的 <see cref="SkinType"/>：Dark 为深色，其余（Default、Violet）为浅色。
    /// </summary>
    public static void ApplyTheme(SkinType skin, ResourceDictionary resources = null) =>
        ApplyTheme(skin == SkinType.Dark ? ThemeMode.Dark : ThemeMode.Light, resources);

    /// <summary>
    ///     应用界面风格，深浅主题不变。<paramref name="resources"/> 默认是 Application.Current.Resources。
    ///     可以在建主窗口之前调用，也可以运行中切换；要播放扩散动画用 ThemeTransition.Apply。
    /// </summary>
    public static void ApplyStyle(UIStyle style, ResourceDictionary resources = null)
    {
        DetectCurrentPalette(resources);
        if (Style != style)
        {
            Style = style;
            State.Raise();
        }

        ApplyPalette(Mode == ThemeMode.System ? !IsSystemInLightMode() : IsDark, resources);
    }

    /// <summary>
    ///     换品牌主色，深浅主题和界面风格不变；之后再切换主题或风格，主色保持。传 null 恢复默认的绿色。
    ///     <para>
    ///         只换强调色（主色按钮、选中、焦点、强调文字等），背景和状态色不变。主色与底色太接近、
    ///         或压不住白字时会自动调深浅，太亮的主色（黄、浅青）改配深色字，所以实际画出来的可能与传入的略有不同。
    ///         主色接近红、橙、黄、蓝时会与危险、警告、信息的颜色相近，状态不要只靠颜色区分。
    ///     </para>
    /// </summary>
    /// <param name="accent">品牌主色，忽略透明度。</param>
    /// <param name="resources">默认是 Application.Current.Resources。</param>
    public static void ApplyAccent(Color? accent, ResourceDictionary resources = null)
    {
        DetectCurrentPalette(resources);
        Accent = accent is { } color ? Color.FromRgb(color.R, color.G, color.B) : null;
        ApplyPalette(Mode == ThemeMode.System ? !IsSystemInLightMode() : IsDark, resources);
    }

    /// <summary>
    ///     切换界面密度（控件高度、表格行高、勾选框和图标大小），已打开的界面立即更新。
    ///     <para>带 .Small 的样式、页面里写死的 Height 不跟随；页面自己要跟随时用 <c>{DynamicResource DefaultControlHeight}</c>。</para>
    /// </summary>
    /// <param name="density">目标密度。</param>
    /// <param name="resources">默认是 Application.Current.Resources。</param>
    public static void ApplyDensity(UIDensity density, ResourceDictionary resources = null)
    {
        Density = density;
        var merged = (resources ?? Application.Current?.Resources)?.MergedDictionaries;
        if (merged == null)
        {
            return;
        }

        for (var i = merged.Count - 1; i >= 0; i--)
        {
            if (merged[i] is DensityMetrics metrics)
            {
                if (metrics.Density == density)
                {
                    return;
                }

                merged.RemoveAt(i);
            }
        }

        if (density != UIDensity.Standard)
        {
            // 放最后：要盖过 Themes/Default.xaml 里的标准尺寸
            merged.Add(new DensityMetrics(density));
        }
    }

    /// <summary>
    ///     切换控件质感，已打开的界面立即更新；深浅主题、界面风格、主色和密度都不变，也不替换色板。
    /// </summary>
    /// <param name="material">目标质感。</param>
    public static void ApplyMaterial(UIMaterial material)
    {
        if (Material == material)
        {
            return;
        }

        Material = material;
        MaterialChanged?.Invoke(null, EventArgs.Empty);
    }

    /// <summary>控件质感变化后触发（在 UI 线程上）。</summary>
    public static event EventHandler MaterialChanged;

    /// <summary>
    ///     按某个元素能找到的 BackgroundColor 判断它当前处在深色还是浅色色板下。
    ///     不使用 ThemeManager、仍用旧写法切换皮肤的程序也能得到正确结果。
    /// </summary>
    public static bool IsDarkBackground(FrameworkElement element)
    {
        var resource = element?.TryFindResource("BackgroundColor") ?? Application.Current?.TryFindResource("BackgroundColor");
        if (resource is not Color color)
        {
            return IsDark;
        }

        // 相对亮度（sRGB 近似）
        var luminance = (0.2126 * color.R + 0.7152 * color.G + 0.0722 * color.B) / 255;
        return luminance < 0.5;
    }

    private static bool _detected;

    /// <summary>
    ///     第一次应用前，按 App.xaml 里已经合并的色板定出当前的深浅和风格：
    ///     只合并了 Dark.xaml、没调用过 ApplyTheme 的程序，换风格时不能变成浅色，反过来也一样。
    /// </summary>
    private static void DetectCurrentPalette(ResourceDictionary resources)
    {
        if (_detected) return;
        _detected = true;

        resources ??= Application.Current?.Resources;
        if (resources == null || FindPalette(resources).palette is not { } palette) return;

        IsDark = IsPalette(palette, PalettePathDark) || IsPalette(palette, PalettePathFlatDark);
        Mode = IsDark ? ThemeMode.Dark : ThemeMode.Light;
        if (IsPalette(palette, PalettePathFlatLight) || IsPalette(palette, PalettePathFlatDark))
        {
            Style = UIStyle.Flat;
            State.Raise();
        }
    }

    private static void ApplyPalette(bool dark, ResourceDictionary resources)
    {
        resources ??= Application.Current?.Resources;
        if (resources == null)
        {
            return;
        }

        var path = Style == UIStyle.Flat
            ? dark ? PalettePathFlatDark : PalettePathFlatLight
            : dark ? PalettePathDark : PalettePathLight;
        var (owner, index, current) = FindPalette(resources);

        // 换过主色时，算出来的那份紧跟在色板后面
        var overlay = owner != null && index + 1 < owner.MergedDictionaries.Count ? owner.MergedDictionaries[index + 1] as AccentPalette : null;
        var samePalette = current != null && IsPalette(current, path);
        if (samePalette && overlay?.Accent == Accent)
        {
            // 已经是目标外观：不重复替换
            IsDark = dark;
            return;
        }

        if (!samePalette)
        {
            current = new ResourceDictionary
            {
                Source = new Uri(string.Format(PaletteUriFormat, path), UriKind.Absolute)
            };

            if (owner != null)
            {
                owner.MergedDictionaries[index] = current;
            }
            else
            {
                // 资源里没有色板：放到最前面，保证 Themes/Default.xaml 里的样式能找到画刷
                resources.MergedDictionaries.Insert(0, current);
                index = 0;
            }
        }

        var merged = (owner ?? resources).MergedDictionaries;
        var accentPalette = Accent is { } accent ? new AccentPalette(current, accent, dark) : null;
        if (overlay != null && accentPalette != null)
        {
            merged[index + 1] = accentPalette;
        }
        else if (overlay != null)
        {
            merged.RemoveAt(index + 1);
        }
        else if (accentPalette != null)
        {
            merged.Insert(index + 1, accentPalette);
        }

        IsDark = dark;
        ThemeChanged?.Invoke(null, EventArgs.Empty);
    }

    /// <summary>深度优先查找已合并的色板字典，返回它所在的父字典和下标。</summary>
    private static (ResourceDictionary owner, int index, ResourceDictionary palette) FindPalette(ResourceDictionary dictionary)
    {
        var merged = dictionary.MergedDictionaries;
        for (var i = 0; i < merged.Count; i++)
        {
            var child = merged[i];
            if (IsPalette(child, PalettePathLight) || IsPalette(child, PalettePathDark) ||
                IsPalette(child, PalettePathFlatLight) || IsPalette(child, PalettePathFlatDark))
            {
                return (dictionary, i, child);
            }

            var found = FindPalette(child);
            if (found.palette != null)
            {
                return found;
            }
        }

        return (null, -1, null);
    }

    private static bool IsPalette(ResourceDictionary dictionary, string path)
    {
        var source = dictionary.Source?.OriginalString;
        return source != null
               && source.IndexOf("PF.UI.Resources;component", StringComparison.OrdinalIgnoreCase) >= 0
               && source.EndsWith(path, StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsSystemInLightMode()
    {
        try
        {
            return SystemHelper.DetermineIfInLightThemeMode();
        }
        catch
        {
            return true;
        }
    }

    private static void SetFollowingSystem(bool follow)
    {
        if (follow == _isFollowingSystem)
        {
            return;
        }

        _isFollowingSystem = follow;
        if (follow)
        {
            SystemEvents.UserPreferenceChanged += SystemEvents_UserPreferenceChanged;
        }
        else
        {
            SystemEvents.UserPreferenceChanged -= SystemEvents_UserPreferenceChanged;
        }
    }

    private static void SystemEvents_UserPreferenceChanged(object sender, UserPreferenceChangedEventArgs e)
    {
        if (e.Category != UserPreferenceCategory.General || Mode != ThemeMode.System)
        {
            return;
        }

        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher == null)
        {
            return;
        }

        dispatcher.BeginInvoke(new Action(() =>
        {
            if (Mode == ThemeMode.System)
            {
                ApplyPalette(!IsSystemInLightMode(), null);
            }
        }));
    }

    /// <summary>XAML 绑定用的界面风格状态，见 <see cref="State"/>。</summary>
    public sealed class ThemeState : INotifyPropertyChanged
    {
        internal ThemeState()
        {
        }

        /// <summary>同 <see cref="ThemeManager.Style"/>。</summary>
        public UIStyle Style => ThemeManager.Style;

        /// <summary>当前是扁平风格。</summary>
        public bool IsFlat => ThemeManager.Style == UIStyle.Flat;

        /// <inheritdoc />
        public event PropertyChangedEventHandler PropertyChanged;

        internal void Raise()
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Style)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsFlat)));
        }
    }
}