namespace PF.UI.Shared.Data;

/// <summary>
///     界面密度：控件高度、表格行高、勾选框和图标的大小。
///     用 <see cref="PF.UI.Shared.Tools.ThemeManager.ApplyDensity" /> 切换，与深浅主题、界面风格互相独立。
/// </summary>
public enum UIDensity
{
    /// <summary>标准（默认）：控件高 30。</summary>
    Standard,

    /// <summary>紧凑：控件高 28，表格行更矮，适合信息量大的桌面界面。</summary>
    Compact,

    /// <summary>触摸：控件高 44，勾选框、开关和图标放大，适合触摸屏或戴手套操作。</summary>
    Touch
}