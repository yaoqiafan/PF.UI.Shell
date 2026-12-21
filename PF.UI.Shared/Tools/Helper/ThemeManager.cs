using System;
using System.Windows;
using System.Windows.Media;
using Microsoft.Win32;
using PF.UI.Shared.Data;
using PF.UI.Shared.Tools.Helper;
// .NET 9 起 WPF 自带 System.Windows.ThemeMode，与本库同名，net10 目标下需显式指定
using ThemeMode = PF.UI.Shared.Data.ThemeMode;

namespace PF.UI.Shared.Tools;

/// <summary>
///     主题管理：切换深浅主题时只替换色板字典（Colors/Default.xaml ↔ Colors/Dark.xaml），
///     不重载 Themes/Default.xaml。色板里的画刷颜色写死并冻结，样式里的 {DynamicResource XxxBrush} 原地更新。
/// </summary>
/// <remarks>
///     <para>
///         下游 App.xaml 原有的两层 MergedDictionaries 写法照常可用，不必迁移：ApplyTheme 会在资源里找到
///         已合并的色板字典并原地替换；找不到时把色板插到最前面。
///     </para>
///     <para>
///         用法：<c>ThemeManager.ApplyTheme(ThemeMode.Dark);</c>，跟随系统：<c>ThemeManager.ApplyTheme(ThemeMode.System);</c>。
///         pf:Window 会订阅 <see cref="ThemeChanged"/>，同步 Win11 深色标题栏。
///     </para>
/// </remarks>
public static class ThemeManager
{
    private const string PalettePathLight = "Colors/Default.xaml";
    private const string PalettePathDark = "Colors/Dark.xaml";
    private const string PaletteUriFormat = "pack://application:,,,/PF.UI.Resources;component/{0}";

    private static bool _isFollowingSystem;

    /// <summary>最近一次 <see cref="ApplyTheme(ThemeMode, ResourceDictionary)"/> 传入的模式。</summary>
    public static ThemeMode Mode { get; private set; } = ThemeMode.Light;

    /// <summary>当前实际使用的是否为深色色板（<see cref="ThemeMode.System"/> 时按系统设置算）。</summary>
    public static bool IsDark { get; private set; }

    /// <summary>色板替换完成后触发（在 UI 线程上）。</summary>
    public static event EventHandler ThemeChanged;

    /// <summary>
    ///     应用主题。<paramref name="resources"/> 默认是 Application.Current.Resources。
    /// </summary>
    public static void ApplyTheme(ThemeMode mode, ResourceDictionary resources = null)
    {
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

    private static void ApplyPalette(bool dark, ResourceDictionary resources)
    {
        resources ??= Application.Current?.Resources;
        if (resources == null)
        {
            return;
        }

        var path = dark ? PalettePathDark : PalettePathLight;
        var (owner, index, current) = FindPalette(resources);

        if (current != null && IsPalette(current, path))
        {
            // 已经是目标色板：不重复替换
            IsDark = dark;
            return;
        }

        var palette = new ResourceDictionary
        {
            Source = new Uri(string.Format(PaletteUriFormat, path), UriKind.Absolute)
        };

        if (owner != null)
        {
            owner.MergedDictionaries[index] = palette;
        }
        else
        {
            // 资源里没有色板：放到最前面，保证 Themes/Default.xaml 里的样式能找到画刷
            resources.MergedDictionaries.Insert(0, palette);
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
            if (IsPalette(child, PalettePathLight) || IsPalette(child, PalettePathDark))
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
}
