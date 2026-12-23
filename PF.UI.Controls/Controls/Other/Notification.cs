using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using PF.UI.Shared.Data;
using PF.UI.Shared.Tools;

namespace PF.UI.Controls;

/// <summary>
///     屏幕右下角的系统通知（独立窗口，置顶、不抢焦点、不进任务栏）。
///     <para>
///         3.0：窗口一出现就停在最终位置，滑入 / 滑出改为在窗口内部移动内容（以前是移动整个窗口，
///         右侧接了副屏时会从副屏滑进来、滑到副屏上，移动 HWND 也不流畅）；按主屏工作区的右下角定位
///         （任务栏在左边或上边时以前会偏）；同时开着多条时依次往上叠，不再重叠在同一位置；
///         中间一条关掉后，上面的依次回落补上空位。
///     </para>
/// </summary>
public sealed class Notification : System.Windows.Window
{
    private const int WaitTime = 6;

    /// <summary>当前开着的通知（新的叠在上面）。</summary>
    private static readonly List<Notification> OpenNotifications = new();

    /// <summary>
    ///     计数
    /// </summary>
    private int _tickCount;

    /// <summary>
    ///     关闭计时器
    /// </summary>
    private DispatcherTimer? _timerClose;

    private ShowAnimation ShowAnimation { get; set; }

    private bool _shouldBeClosed;

    private TranslateTransform? _move;

    /// <summary>这条通知该在的 Top（回落动画进行中时 Top 还没到，叠放按它算）。</summary>
    private double _slotTop;

    /// <summary>
    ///     有通知关掉后，上面的依次回落补上空位（0.25 秒）。只上下移动，不会经过副屏。
    /// </summary>
    private static void Relayout()
    {
        var area = SystemParameters.WorkArea;
        var bottom = area.Bottom;
        foreach (var n in OpenNotifications)
        {
            var target = Math.Max(area.Top, bottom - n.ActualHeight);
            if (Math.Abs(target - n._slotTop) > 0.5)
            {
                n._slotTop = target;
                n.BeginAnimation(TopProperty, AnimationHelper.CreateAnimation(target, 250));
            }

            bottom = n._slotTop;
        }
    }

    public Notification()
    {
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
    }

    public static Notification Show(object content, ShowAnimation showAnimation = ShowAnimation.None, bool staysOpen = false)
    {
        var notification = new Notification
        {
            Content = content,
            Opacity = 0,
            ShowAnimation = showAnimation
        };

        notification.Show();

        // 叠在已开着的通知上面（按主屏工作区右下角）
        var area = SystemParameters.WorkArea;
        var bottom = OpenNotifications.Count == 0 ? area.Bottom : OpenNotifications[^1]._slotTop;
        notification.Left = area.Right - notification.ActualWidth;
        notification._slotTop = Math.Max(area.Top, bottom - notification.ActualHeight);
        notification.Top = notification._slotTop;
        OpenNotifications.Add(notification);

        var move = notification.GetMoveTransform();
        switch (showAnimation)
        {
            case ShowAnimation.HorizontalMove when move != null:
                move.X = notification.ActualWidth;
                notification.Opacity = 1;
                move.BeginAnimation(TranslateTransform.XProperty, AnimationHelper.CreateAnimation(0));
                break;
            case ShowAnimation.VerticalMove when move != null:
                move.Y = notification.ActualHeight;
                notification.Opacity = 1;
                move.BeginAnimation(TranslateTransform.YProperty, AnimationHelper.CreateAnimation(0));
                break;
            case ShowAnimation.Fade:
                notification.BeginAnimation(OpacityProperty, AnimationHelper.CreateAnimation(1));
                break;
            default:
                notification.Opacity = 1;
                break;
        }

        if (!staysOpen) notification.StartTimer();

        return notification;
    }

    /// <summary>模板根元素上的位移（窗口本身不动，只在窗口里移动内容；窗口外的部分自然被裁掉）。</summary>
    private TranslateTransform? GetMoveTransform()
    {
        if (_move != null)
        {
            return _move;
        }

        if (VisualChildrenCount == 0 || GetVisualChild(0) is not UIElement root)
        {
            return null;
        }

        _move = new TranslateTransform();
        root.RenderTransform = _move;
        return _move;
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        base.OnClosing(e);

        if (_shouldBeClosed || e.Cancel)
        {
            return;
        }

        // 开始关闭后计时器不能再触发 Close()，否则会打断关闭动画
        StopTimer();

        AnimationTimeline? animation = null;
        DependencyProperty? property = null;
        Animatable? target = null;
        switch (ShowAnimation)
        {
            case ShowAnimation.HorizontalMove when _move != null:
                animation = AnimationHelper.CreateAnimation(ActualWidth);
                property = TranslateTransform.XProperty;
                target = _move;
                break;
            case ShowAnimation.VerticalMove when _move != null:
                animation = AnimationHelper.CreateAnimation(ActualHeight);
                property = TranslateTransform.YProperty;
                target = _move;
                break;
            case ShowAnimation.Fade:
                animation = AnimationHelper.CreateAnimation(0);
                property = OpacityProperty;
                break;
        }

        if (animation == null)
        {
            return;
        }

        e.Cancel = true;
        _shouldBeClosed = true;
        animation.Completed += Animation_Completed;
        if (target != null)
        {
            target.BeginAnimation(property!, animation);
        }
        else
        {
            BeginAnimation(property!, animation);
        }
    }

    private void Animation_Completed(object? sender, EventArgs e) => Close();

    /// <summary>
    ///     停止计时器
    /// </summary>
    private void StopTimer()
    {
        _timerClose?.Stop();
    }

    protected override void OnClosed(EventArgs e)
    {
        // 运行中的 DispatcherTimer 会被 Dispatcher 持有，不停掉的话已关闭的窗口永远无法回收
        StopTimer();
        if (OpenNotifications.Remove(this))
        {
            Relayout();
        }

        base.OnClosed(e);
    }

    private void StartTimer()
    {
        StopTimer();
        _timerClose = new DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(1)
        };
        _timerClose.Tick += delegate
        {
            if (IsMouseOver)
            {
                _tickCount = 0;
                return;
            }

            _tickCount++;
            if (_tickCount >= WaitTime) Close();
        };
        _timerClose.Start();
    }
}
