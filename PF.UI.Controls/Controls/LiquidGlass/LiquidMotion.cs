namespace PF.UI.Controls;

/// <summary>液态玻璃质感下，选中块滑到新一项的动效。全局参数，由 <see cref="LiquidGlassOptions.Motion" /> 指定。</summary>
public enum LiquidMotion
{
    /// <summary>每次随机选一种，不连续重复。默认。</summary>
    Random,

    /// <summary>拉断：拉长后中间变细，断成两滴，后一滴追上去融合。</summary>
    Split,

    /// <summary>果冻：前沿先到，后沿再弹过去，始终是一整块。</summary>
    Stretch,

    /// <summary>水珠：散成三颗大小不同的水珠，一颗接一颗汇到新一项。</summary>
    Beads,

    /// <summary>凝珠：缩成一颗水珠飞过去，落下时摊开。</summary>
    Condense,

    /// <summary>搭桥：伸出一条水桥搭到新一项，水从桥上流过去，旧的一头流空。</summary>
    Bridge
}
