using System;
using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Media.Animation;
using PF.UI.Shared.Data;
using PF.UI.Shared.Tools;

namespace PF.UI.Controls;

/// <summary>
///     进度条附加属性（3.0）。
/// </summary>
public static class ProgressBarAttach
{
    /// <summary>
    ///     进度平滑（默认 False）：值变化时显示值 0.25 秒走到新值，指示条与文字一起平滑增长，不再跳变。
    ///     动画只作用在显示上，绑定的数据源不受影响（动画值不会写回）；刷新比 0.25 秒还快时显示会稍慢于真实值。
    ///     ProgressBar、CircleProgressBar、WaveProgressBar 等 RangeBase 都可以用；跟随 <see cref="AnimationAssist.IsEnabled" />。
    /// </summary>
    public static readonly DependencyProperty SmoothValueProperty = DependencyProperty.RegisterAttached(
        "SmoothValue", typeof(bool), typeof(ProgressBarAttach), new PropertyMetadata(ValueBoxes.FalseBox, OnSmoothValueChanged));

    public static void SetSmoothValue(DependencyObject element, bool value) => element.SetValue(SmoothValueProperty, ValueBoxes.BooleanBox(value));

    public static bool GetSmoothValue(DependencyObject element) => (bool) element.GetValue(SmoothValueProperty);

    /// <summary>上一次看到的基础值（绑定 / 代码设的真实值），用来区分“新值到了”和“动画在走”。</summary>
    private static readonly DependencyProperty LastBaseValueProperty = DependencyProperty.RegisterAttached(
        "LastBaseValue", typeof(double), typeof(ProgressBarAttach), new PropertyMetadata(double.NaN));

    private static void OnSmoothValueChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not RangeBase range)
        {
            return;
        }

        range.ValueChanged -= OnValueChanged;
        if ((bool) e.NewValue)
        {
            range.SetValue(LastBaseValueProperty, BaseValue(range));
            range.ValueChanged += OnValueChanged;
        }
        else
        {
            range.BeginAnimation(RangeBase.ValueProperty, null);
            range.ClearValue(LastBaseValueProperty);
        }
    }

    private static double BaseValue(RangeBase range) =>
        range.GetAnimationBaseValue(RangeBase.ValueProperty) is double v ? v : range.Value;

    private static void OnValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        var range = (RangeBase) sender;
        var target = BaseValue(range);
        var last = (double) range.GetValue(LastBaseValueProperty);
        if (target.Equals(last))
        {
            // 动画每帧都会触发 ValueChanged，基础值没变就不是新值
            return;
        }

        range.SetValue(LastBaseValueProperty, target);
        if (!range.IsLoaded || !AnimationAssist.IsEnabled || double.IsNaN(last))
        {
            range.BeginAnimation(RangeBase.ValueProperty, null);
            return;
        }

        // 从正在显示的值（旧值或上一段动画的当前值）走向基础值。只给 From 不给 To：终点始终跟随基础值，
        // 动画期间新值到了也会走过去；播完即去掉（Stop），之后显示的就是基础值，下一次变化照常触发。
        // 不能给 To 并保持终点：那样基础值再变时显示值不变、ValueChanged 不触发，进度会卡住。
        range.BeginAnimation(RangeBase.ValueProperty, new DoubleAnimation
        {
            From = e.OldValue,
            Duration = TimeSpan.FromMilliseconds(250),
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut },
            FillBehavior = FillBehavior.Stop
        }, HandoffBehavior.SnapshotAndReplace);
    }
}
