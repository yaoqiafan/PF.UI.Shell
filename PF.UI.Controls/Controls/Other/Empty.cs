using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Animation;
using PF.UI.Shared.Data;
using PF.UI.Shared.Tools;

namespace PF.UI.Controls;

public class Empty : ContentControl
{
    public Empty()
    {
        IsVisibleChanged += OnIsVisibleChanged;
    }

    /// <summary>
    ///     出现时 0.2 秒淡入（3.0）：列表 / 表格数据清空、页面打开时为空都会播放。
    ///     <see cref="AnimationAssist.IsEnabled" /> 为 False（Windows 关闭动画效果、远程桌面、程序强制关闭）时直接显示。
    /// </summary>
    private void OnIsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (!(bool) e.NewValue || !AnimationAssist.IsEnabled)
        {
            return;
        }

        BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(200))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut },
            FillBehavior = FillBehavior.Stop
        });
    }
    public static readonly DependencyProperty DescriptionProperty = DependencyProperty.Register(
        nameof(Description), typeof(object), typeof(Empty), new PropertyMetadata(default(object)));

    public object Description
    {
        get => GetValue(DescriptionProperty);
        set => SetValue(DescriptionProperty, value);
    }

    public static readonly DependencyProperty LogoProperty = DependencyProperty.Register(
        nameof(Logo), typeof(object), typeof(Empty), new PropertyMetadata(default(object)));

    public object Logo
    {
        get => GetValue(LogoProperty);
        set => SetValue(LogoProperty, value);
    }

    /// <summary>加在列表、表格上：没有数据时显示空状态，默认 False。</summary>
    public static readonly DependencyProperty ShowEmptyProperty = DependencyProperty.RegisterAttached(
        "ShowEmpty", typeof(bool), typeof(Empty), new FrameworkPropertyMetadata(ValueBoxes.FalseBox, FrameworkPropertyMetadataOptions.Inherits));

    public static void SetShowEmpty(DependencyObject element, bool value)
        => element.SetValue(ShowEmptyProperty, ValueBoxes.BooleanBox(value));

    public static bool GetShowEmpty(DependencyObject element)
        => (bool) element.GetValue(ShowEmptyProperty);
}
