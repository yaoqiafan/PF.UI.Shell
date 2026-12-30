namespace PF.UI.Shared.Data;

/// <summary>
///     控件质感，与界面风格（<see cref="UIStyle" />）、深浅主题、主色互相独立。
///     用 <see cref="PF.UI.Shared.Tools.ThemeManager.ApplyMaterial" /> 切换。
/// </summary>
public enum UIMaterial
{
    /// <summary>标准（默认）。</summary>
    Standard,

    /// <summary>
    ///     液态玻璃：侧边菜单、按钮组、胶囊选项卡的选中块，以及开关、滑块数值提示变成会融合的玻璃水滴，其他控件不变。
    ///     没有显卡加速、远程桌面或关闭动画时自动按标准显示。
    /// </summary>
    LiquidGlass
}
