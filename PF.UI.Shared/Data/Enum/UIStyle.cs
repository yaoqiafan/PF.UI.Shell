namespace PF.UI.Shared.Data;

/// <summary>
///     界面风格，与深浅主题（<see cref="ThemeMode" />）互相独立，共四种组合。
///     用 <see cref="PF.UI.Shared.Tools.ThemeManager.ApplyStyle" /> 切换。
/// </summary>
public enum UIStyle
{
    /// <summary>微浮雕（默认）：按钮、菜单卡片微微凸起，带顶缘高光和底部投影。</summary>
    Emboss,

    /// <summary>扁平：纯色块、无高光和投影，侧边菜单为整行底色加左侧色条。</summary>
    Flat
}