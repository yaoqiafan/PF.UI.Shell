namespace PF.UI.Shared.Data;

public enum TransitionMode
{
    Right2Left,
    Left2Right,
    Bottom2Top,
    Top2Bottom,
    Right2LeftWithFade,
    Left2RightWithFade,
    Bottom2TopWithFade,
    Top2BottomWithFade,
    Fade,
    Custom,

    /// <summary>淡入并上移 12 px，0.25 秒（3.0）。适合切页；追加在末尾，已有枚举值不变。</summary>
    FadeSlideUp
}
