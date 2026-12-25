using System.Windows;
using System.Windows.Media;

namespace PF.UI.Controls;

public static class RippleAssist
{
    #region ClipToBounds

    /// <summary>水波纹是否限制在控件范围内，默认 True。</summary>
    public static readonly DependencyProperty ClipToBoundsProperty = DependencyProperty.RegisterAttached(
        "ClipToBounds", typeof(bool), typeof(RippleAssist),
        new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.Inherits));

    public static void SetClipToBounds(DependencyObject element, bool value) => element.SetValue(ClipToBoundsProperty, value);
    public static bool GetClipToBounds(DependencyObject element) => (bool)element.GetValue(ClipToBoundsProperty);

    #endregion

    #region IsCentered

    /// <summary>水波纹从控件中心扩散，默认 False（从点击处扩散）。适合图标按钮。</summary>
    public static readonly DependencyProperty IsCenteredProperty = DependencyProperty.RegisterAttached(
        "IsCentered", typeof(bool), typeof(RippleAssist),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.Inherits));

    public static void SetIsCentered(DependencyObject element, bool value) => element.SetValue(IsCenteredProperty, value);
    public static bool GetIsCentered(DependencyObject element) => (bool)element.GetValue(IsCenteredProperty);

    #endregion

    #region IsDisabled

    /// <summary>关闭水波纹，默认 False。控件样式里请用 IsRippleEnabled，它会同步到这里。</summary>
    public static readonly DependencyProperty IsDisabledProperty = DependencyProperty.RegisterAttached(
        "IsDisabled", typeof(bool), typeof(RippleAssist),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.Inherits));

    public static void SetIsDisabled(DependencyObject element, bool value) => element.SetValue(IsDisabledProperty, value);
    public static bool GetIsDisabled(DependencyObject element) => (bool)element.GetValue(IsDisabledProperty);

    #endregion

    #region RippleSizeMultiplier

    /// <summary>水波纹大小的倍数，默认 1。</summary>
    public static readonly DependencyProperty RippleSizeMultiplierProperty = DependencyProperty.RegisterAttached(
        "RippleSizeMultiplier", typeof(double), typeof(RippleAssist),
        new FrameworkPropertyMetadata(1.0, FrameworkPropertyMetadataOptions.Inherits));

    public static void SetRippleSizeMultiplier(DependencyObject element, double value) => element.SetValue(RippleSizeMultiplierProperty, value);
    public static double GetRippleSizeMultiplier(DependencyObject element) => (double)element.GetValue(RippleSizeMultiplierProperty);

    #endregion

    #region Feedback

    /// <summary>水波纹的颜色。</summary>
    public static readonly DependencyProperty FeedbackProperty = DependencyProperty.RegisterAttached(
        "Feedback", typeof(Brush), typeof(RippleAssist),
        new FrameworkPropertyMetadata(default(Brush), FrameworkPropertyMetadataOptions.Inherits | FrameworkPropertyMetadataOptions.AffectsRender, OnFeedbackChanged));

    private static void OnFeedbackChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is Ripple ripple && ripple.TemplatedParent is FrameworkElement parent)
            ripple.SetCurrentValue(Ripple.FeedbackProperty, GetFeedback(parent));
    }

    public static void SetFeedback(DependencyObject element, Brush value) => element.SetValue(FeedbackProperty, value);
    public static Brush GetFeedback(DependencyObject element) => (Brush)element.GetValue(FeedbackProperty);

    #endregion

    #region RippleOnTop

    /// <summary>水波纹画在内容上面，默认 False（画在内容下面）。</summary>
    public static readonly DependencyProperty RippleOnTopProperty = DependencyProperty.RegisterAttached(
        "RippleOnTop", typeof(bool), typeof(RippleAssist),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.Inherits | FrameworkPropertyMetadataOptions.AffectsRender));

    public static void SetRippleOnTop(DependencyObject element, bool value) => element.SetValue(RippleOnTopProperty, value);
    public static bool GetRippleOnTop(DependencyObject element) => (bool)element.GetValue(RippleOnTopProperty);

    #endregion

    #region IsRippleEnabled

    /// <summary>
    /// 主开关：设置为 True 时，模板内嵌的 Ripple 效果将激活。
    /// 继承属性，父级设置后自动传递给所有后代。
    /// 命名为 IsRippleEnabled 以避免与 UIElement.IsEnabled 产生绑定路径歧义。
    /// </summary>
    public static readonly DependencyProperty IsRippleEnabledProperty = DependencyProperty.RegisterAttached(
        "IsRippleEnabled", typeof(bool), typeof(RippleAssist),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.Inherits, OnIsRippleEnabledChanged));

    private static void OnIsRippleEnabledChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is Ripple ripple && ripple.TemplatedParent is FrameworkElement parent)
            ripple.SetCurrentValue(IsDisabledProperty, !GetIsRippleEnabled(parent));
    }

    public static void SetIsRippleEnabled(DependencyObject element, bool value) => element.SetValue(IsRippleEnabledProperty, value);
    public static bool GetIsRippleEnabled(DependencyObject element) => (bool)element.GetValue(IsRippleEnabledProperty);

    #endregion

    #region ReleaseFillDuration

    /// <summary>
    /// 松开鼠标后涟漪扩散铺满的最长用时（毫秒，默认 300），按松开时已扩散的比例缩短。
    /// 点击后紧接着有耗时动作的控件（侧边菜单点击即切页）设短一些，让涟漪在 UI 线程忙起来之前铺满。
    /// 继承属性，通常由控件样式设置。
    /// </summary>
    public static readonly DependencyProperty ReleaseFillDurationProperty = DependencyProperty.RegisterAttached(
        "ReleaseFillDuration", typeof(double), typeof(RippleAssist),
        new FrameworkPropertyMetadata(300.0, FrameworkPropertyMetadataOptions.Inherits));

    public static void SetReleaseFillDuration(DependencyObject element, double value) => element.SetValue(ReleaseFillDurationProperty, value);
    public static double GetReleaseFillDuration(DependencyObject element) => (double)element.GetValue(ReleaseFillDurationProperty);

    #endregion

    #region CornerRadius

    /// <summary>
    /// 传递给模板内嵌 Ripple 的圆角半径，使涟漪裁剪匹配宿主控件的圆角。
    /// 继承属性，通常由控件样式统一设置。
    /// </summary>
    public static readonly DependencyProperty CornerRadiusProperty = DependencyProperty.RegisterAttached(
        "CornerRadius", typeof(CornerRadius), typeof(RippleAssist),
        new FrameworkPropertyMetadata(default(CornerRadius), FrameworkPropertyMetadataOptions.Inherits));

    public static void SetCornerRadius(DependencyObject element, CornerRadius value) => element.SetValue(CornerRadiusProperty, value);
    public static CornerRadius GetCornerRadius(DependencyObject element) => (CornerRadius)element.GetValue(CornerRadiusProperty);

    #endregion
}
