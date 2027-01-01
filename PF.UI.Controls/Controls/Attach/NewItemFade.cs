using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using PF.UI.Shared.Tools;

namespace PF.UI.Controls;

/// <summary>
///     新增项淡入（DataGridAttach.FadeInNewRows / ListBoxAttach.FadeInNewItems 共用）：
///     只对集合“新增”通知里的项、在它的容器生成时淡入（0.2 秒），所以滚动时虚拟化重用的行不会闪。
///     新增后到下一次空闲之前没有生成容器的项（在可视区域外）就不再播放。
/// </summary>
internal static class NewItemFade
{
    /// <summary>一轮里超过这么多新增项就算批量载入：一屏也显示不下，逐项查找容器还会让载入变慢。</summary>
    private const int MaxPending = 100;

    private sealed class State
    {
        public readonly HashSet<object> Pending = new(ReferenceEqualityComparer.Instance);

        public bool ClearQueued;

        /// <summary>这一轮新增太多（批量载入），不再播放。</summary>
        public bool Skip;
    }

    private static readonly ConditionalWeakTable<ItemsControl, State> States = new();

    public static void Attach(ItemsControl control, bool enabled)
    {
        ((INotifyCollectionChanged) control.Items).CollectionChanged -= GetHandler(control).Changed;
        control.ItemContainerGenerator.StatusChanged -= GetHandler(control).Generated;
        if (!enabled)
        {
            States.Remove(control);
            return;
        }

        States.GetValue(control, _ => new State());
        ((INotifyCollectionChanged) control.Items).CollectionChanged += GetHandler(control).Changed;
        control.ItemContainerGenerator.StatusChanged += GetHandler(control).Generated;
    }

    // 事件处理器要能退订：每个控件一个固定的处理器对象
    private static readonly ConditionalWeakTable<ItemsControl, Handler> Handlers = new();

    private static Handler GetHandler(ItemsControl control) => Handlers.GetValue(control, c => new Handler(c));

    private sealed class Handler
    {
        private readonly WeakReference<ItemsControl> _control;

        public Handler(ItemsControl control) => _control = new WeakReference<ItemsControl>(control);

        public void Changed(object? sender, NotifyCollectionChangedEventArgs e)
        {
            if (e.Action != NotifyCollectionChangedAction.Add || e.NewItems == null
                || !_control.TryGetTarget(out var control) || !control.IsLoaded || !AnimationAssist.IsEnabled
                || !States.TryGetValue(control, out var state))
            {
                return;
            }

            if (!state.Skip)
            {
                foreach (var item in e.NewItems)
                {
                    if (item != null) state.Pending.Add(item);
                }

                if (state.Pending.Count > MaxPending)
                {
                    state.Skip = true;
                    state.Pending.Clear();
                }
                else
                {
                    // 已经有容器的（非虚拟化面板会立刻生成）直接播放
                    Play(control, state);
                }
            }

            if (!state.ClearQueued)
            {
                state.ClearQueued = true;
                control.Dispatcher.BeginInvoke(new Action(() =>
                {
                    state.ClearQueued = false;
                    state.Skip = false;
                    state.Pending.Clear();
                }), DispatcherPriority.ApplicationIdle);
            }
        }

        public void Generated(object? sender, EventArgs e)
        {
            if (_control.TryGetTarget(out var control)
                && control.ItemContainerGenerator.Status == GeneratorStatus.ContainersGenerated
                && States.TryGetValue(control, out var state)
                && state.Pending.Count > 0)
            {
                Play(control, state);
            }
        }
    }

    private static void Play(ItemsControl control, State state)
    {
        List<object>? done = null;
        foreach (var item in state.Pending)
        {
            if (control.ItemContainerGenerator.ContainerFromItem(item) is not UIElement container)
            {
                continue;
            }

            container.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0, (double) container.GetAnimationBaseValue(UIElement.OpacityProperty), TimeSpan.FromMilliseconds(200))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut },
                FillBehavior = FillBehavior.Stop
            });
            (done ??= new List<object>()).Add(item);
        }

        if (done == null) return;
        foreach (var item in done)
        {
            state.Pending.Remove(item);
        }
    }
}
