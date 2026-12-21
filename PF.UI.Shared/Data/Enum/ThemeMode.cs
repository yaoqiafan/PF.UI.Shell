namespace PF.UI.Shared.Data;

/// <summary>
///     <see cref="PF.UI.Shared.Tools.ThemeManager"/> 的主题模式。
/// </summary>
public enum ThemeMode
{
    /// <summary>浅色主题（色板 Colors/Default.xaml）。</summary>
    Light,

    /// <summary>深色主题（色板 Colors/Dark.xaml）。</summary>
    Dark,

    /// <summary>跟随 Windows 的“应用模式”深浅设置，系统切换时自动跟着切换。</summary>
    System
}
