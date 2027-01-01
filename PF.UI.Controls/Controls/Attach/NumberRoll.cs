using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Animation;
using PF.UI.Shared.Tools;

namespace PF.UI.Controls;

/// <summary>
///     数字滚动（3.0，默认不用，需要的地方自己加）：加在 TextBlock 上，
///     <c>pf:NumberRoll.Value="{Binding Output}"</c> 变化时数字从当前显示值滚到新值，每帧按 <see cref="FormatProperty" /> 写 Text。
///     <list type="bullet">
///         <item>新值来时从正在显示的值接着滚；刷新比 <see cref="DurationProperty" /> 快时显示会略落后于真实值。</item>
///         <item>第一次赋值、控件未加载或不可见、<see cref="AnimationAssist.IsEnabled" /> 为 False 时直接显示新值。</item>
///         <item>用了它就不要再绑定 TextBlock.Text。</item>
///     </list>
/// </summary>
public static class NumberRoll
{
    /// <summary>要显示的数字，变化时从当前显示的值滚动到新值。</summary>
    public static readonly DependencyProperty ValueProperty = DependencyProperty.RegisterAttached(
        "Value", typeof(double), typeof(NumberRoll), new PropertyMetadata(double.NaN, OnValueChanged));

    public static void SetValue(DependencyObject element, double value) => element.SetValue(ValueProperty, value);

    public static double GetValue(DependencyObject element) => (double) element.GetValue(ValueProperty);

    /// <summary>数字格式（标准或自定义数字格式字符串），默认 "N0"。</summary>
    public static readonly DependencyProperty FormatProperty = DependencyProperty.RegisterAttached(
        "Format", typeof(string), typeof(NumberRoll), new PropertyMetadata("N0", OnFormatChanged));

    public static void SetFormat(DependencyObject element, string value) => element.SetValue(FormatProperty, value);

    public static string GetFormat(DependencyObject element) => (string) element.GetValue(FormatProperty);

    /// <summary>滚动时长，默认 0.4 秒。</summary>
    public static readonly DependencyProperty DurationProperty = DependencyProperty.RegisterAttached(
        "Duration", typeof(Duration), typeof(NumberRoll), new PropertyMetadata(new Duration(TimeSpan.FromMilliseconds(400))));

    public static void SetDuration(DependencyObject element, Duration value) => element.SetValue(DurationProperty, value);

    public static Duration GetDuration(DependencyObject element) => (Duration) element.GetValue(DurationProperty);

    /// <summary>正在显示的值（被动画），变化时写 Text。</summary>
    private static readonly DependencyProperty DisplayValueProperty = DependencyProperty.RegisterAttached(
        "DisplayValue", typeof(double), typeof(NumberRoll), new PropertyMetadata(0.0, OnDisplayValueChanged));

    private static void OnValueChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not TextBlock text)
        {
            return;
        }

        var value = (double) e.NewValue;
        // 动画的起点和终点都必须是有限数：NaN（还没有值）、无穷大（除以 0）直接显示
        var from = (double) text.GetValue(DisplayValueProperty);
        if (!IsFinite(value) || !IsFinite((double) e.OldValue) || !IsFinite(from) || !text.IsLoaded || !text.IsVisible || !AnimationAssist.IsEnabled)
        {
            text.BeginAnimation(DisplayValueProperty, null);
            text.SetValue(DisplayValueProperty, double.IsNaN(value) ? 0.0 : value);
            Write(text);
            return;
        }

        // 动画期间把基础值写成终点，播完就去掉动画，停在新值
        var animation = new DoubleAnimation(from, value, GetDuration(text))
        {
            FillBehavior = FillBehavior.Stop,
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };
        // 每帧都要重新排版文字：数字滚动 30 帧足够
        LoopAnimation.LimitFrameRate(animation, 30);

        text.BeginAnimation(DisplayValueProperty, animation, HandoffBehavior.SnapshotAndReplace);
        text.SetValue(DisplayValueProperty, value);
    }

    private static bool IsFinite(double value) => !double.IsNaN(value) && !double.IsInfinity(value);

    private static void OnFormatChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TextBlock text && !double.IsNaN(GetValue(text)))
        {
            Write(text);
        }
    }

    private static void OnDisplayValueChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TextBlock text)
        {
            Write(text);
        }
    }

    private static void Write(TextBlock text)
    {
        var shown = (double) text.GetValue(DisplayValueProperty);
        string result;
        try
        {
            result = shown.ToString(GetFormat(text), CultureInfo.CurrentCulture);
        }
        catch (FormatException)
        {
            result = shown.ToString(CultureInfo.CurrentCulture);
        }

        text.SetCurrentValue(TextBlock.TextProperty, result);
    }
}
