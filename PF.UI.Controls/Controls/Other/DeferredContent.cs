using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using PF.UI.Shared.Tools;

namespace PF.UI.Controls;

/// <summary>何时构建 <see cref="DeferredContent" /> 的内容。</summary>
public enum DeferredLoadMode
{
    /// <summary>页面显示出来后，在空闲时按顺序分批构建（默认）。</summary>
    Idle,

    /// <summary>滚动到可见区域附近（上下各多一屏）时才构建；不在 ScrollViewer 里时同 Idle。</summary>
    WhenVisible
}

/// <summary>
///     按需加载容器（3.0）：内容写成模板，页面先只建框架，模板里的内容在 UI 线程空闲时分批构建。
///     <para>
///         控件很多的页面一次性构建时，XAML 解析、套模板、排版全在 UI 线程上，这段时间界面不响应、所有动画都停住。
///         把页面按章节放进多个 DeferredContent 后，每批只建一部分（每批最多约 8 ms），批与批之间让出 UI 线程，
///         涟漪、切页动画、鼠标操作照常进行。用法：
///         <code>
///             &lt;pf:DeferredContent&gt;
///                 &lt;DataTemplate&gt; …一个章节的内容… &lt;/DataTemplate&gt;
///             &lt;/pf:DeferredContent&gt;
///         </code>
///     </para>
///     <para>
///         注意：模板里的 x:Name 不会生成后台字段（后台代码要引用的元素放在模板外）；模板外的元素不能用 ElementName 引用模板里的元素。
///         DataContext 继承自 DeferredContent。构建前占 <see cref="PlaceholderHeight" /> 高度，避免下面的内容全部挤上来。
///         关闭动画（AnimationAssist）时同样分批，只是不淡入。
///     </para>
/// </summary>
[ContentProperty(nameof(DeferredTemplate))]
public class DeferredContent : ContentControl
{
    /// <summary>每批最多占用 UI 线程的时间（毫秒）。</summary>
    private const double BatchBudgetMs = 8;

    private static readonly LinkedList<DeferredContent> Queue = new();
    private static bool _scheduled;

    private LinkedListNode<DeferredContent>? _node;
    private ScrollViewer? _scrollViewer;

    /// <summary>占位前使用者自己设的 MinHeight（本地值或 UnsetValue）；null = 没有占位。</summary>
    private object? _savedMinHeight;

    public DeferredContent()
    {
        Focusable = false;
        IsTabStop = false;
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    public static readonly DependencyProperty DeferredTemplateProperty = DependencyProperty.Register(
        nameof(DeferredTemplate), typeof(DataTemplate), typeof(DeferredContent), new PropertyMetadata(default(DataTemplate)));

    /// <summary>要延后构建的内容。</summary>
    public DataTemplate? DeferredTemplate
    {
        get => (DataTemplate?) GetValue(DeferredTemplateProperty);
        set => SetValue(DeferredTemplateProperty, value);
    }

    public static readonly DependencyProperty ModeProperty = DependencyProperty.Register(
        nameof(Mode), typeof(DeferredLoadMode), typeof(DeferredContent), new PropertyMetadata(DeferredLoadMode.Idle));

    /// <summary>何时构建，默认 Idle。</summary>
    public DeferredLoadMode Mode
    {
        get => (DeferredLoadMode) GetValue(ModeProperty);
        set => SetValue(ModeProperty, value);
    }

    public static readonly DependencyProperty PlaceholderHeightProperty = DependencyProperty.Register(
        nameof(PlaceholderHeight), typeof(double), typeof(DeferredContent), new PropertyMetadata(200.0));

    /// <summary>构建前占的高度，默认 200（构建后按实际内容）。</summary>
    public double PlaceholderHeight
    {
        get => (double) GetValue(PlaceholderHeightProperty);
        set => SetValue(PlaceholderHeightProperty, value);
    }

    private static readonly DependencyPropertyKey IsContentLoadedPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(IsContentLoaded), typeof(bool), typeof(DeferredContent), new PropertyMetadata(false));

    public static readonly DependencyProperty IsContentLoadedProperty = IsContentLoadedPropertyKey.DependencyProperty;

    /// <summary>内容是否已经构建。</summary>
    public bool IsContentLoaded => (bool) GetValue(IsContentLoadedProperty);

    /// <summary>
    ///     诊断用：每构建完一块内容（含它的第一次排版）触发一次，参数是这块内容和耗时。
    ///     用来找出页面里哪一块最重，再把它拆细。只在 UI 线程上触发。
    /// </summary>
    public static event Action<DeferredContent, TimeSpan>? ContentBuilt;

    /// <summary>立即构建（例如目录跳转到这一节之前）。已构建时什么也不做。</summary>
    public void LoadNow()
    {
        Dequeue();
        Build(false);
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (IsContentLoaded)
        {
            return;
        }

        if (Content == null && _savedMinHeight == null)
        {
            // 占位高度：记下使用者自己设的 MinHeight，构建后还原
            _savedMinHeight = ReadLocalValue(MinHeightProperty);
            MinHeight = Math.Max(MinHeight, PlaceholderHeight);
        }

        if (Mode == DeferredLoadMode.WhenVisible)
        {
            _scrollViewer = FindScrollViewer(this);
            if (_scrollViewer != null)
            {
                _scrollViewer.ScrollChanged += OnScrollChanged;
                // 等第一次排版完再判断位置
                Dispatcher.BeginInvoke(new Action(CheckVisible), DispatcherPriority.Loaded);
                return;
            }
        }

        Enqueue();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        Dequeue();
        DetachScroll();
    }

    private void OnScrollChanged(object sender, ScrollChangedEventArgs e) => CheckVisible();

    private void CheckVisible()
    {
        if (IsContentLoaded || _node != null || _scrollViewer == null || !IsLoaded)
        {
            return;
        }

        Rect bounds;
        try
        {
            bounds = TransformToAncestor(_scrollViewer).TransformBounds(new Rect(RenderSize));
        }
        catch (InvalidOperationException)
        {
            return;
        }

        // 可见区域上下各多一屏：滚到之前就已经建好
        var viewport = _scrollViewer.ViewportHeight;
        if (bounds.Bottom >= -viewport && bounds.Top <= viewport * 2)
        {
            DetachScroll();
            Enqueue();
        }
    }

    private void DetachScroll()
    {
        if (_scrollViewer != null)
        {
            _scrollViewer.ScrollChanged -= OnScrollChanged;
            _scrollViewer = null;
        }
    }

    private void Enqueue()
    {
        if (_node != null || IsContentLoaded)
        {
            return;
        }

        _node = Queue.AddLast(this);
        if (!_scheduled)
        {
            _scheduled = true;
            Dispatcher.BeginInvoke(new Action(ProcessQueue), DispatcherPriority.Background);
        }
    }

    private void Dequeue()
    {
        if (_node != null)
        {
            Queue.Remove(_node);
            _node = null;
        }
    }

    /// <summary>
    ///     Background 优先级：低于输入和渲染，每批之间界面能先画一帧、先处理鼠标。
    ///     一批里按顺序构建，直到用掉约 8 ms（至少构建一个），剩下的排到下一批。
    ///     耗时的不是实例化模板（很快），而是第一次排版时给每个控件套模板，所以每构建一个就立即排版，把排版时间算进这一批；
    ///     否则一批会把所有章节都放进去，真正的耗时全挤在随后的一次排版里。
    /// </summary>
    private static void ProcessQueue()
    {
        _scheduled = false;
        try
        {
            var watch = Stopwatch.StartNew();
            while (Queue.First is { } first)
            {
                var item = first.Value;
                Queue.RemoveFirst();
                item._node = null;
                if (item.IsLoaded)
                {
                    var itemStart = watch.Elapsed;
                    item.Build(true);
                    item.UpdateLayout();
                    ContentBuilt?.Invoke(item, watch.Elapsed - itemStart);
                }

                if (watch.Elapsed.TotalMilliseconds >= BatchBudgetMs)
                {
                    break;
                }
            }
        }
        finally
        {
            // 某一块抛异常时也要安排下一批，否则排在后面的都不会加载
            if (Queue.First is { } next && !_scheduled)
            {
                _scheduled = true;
                next.Value.Dispatcher.BeginInvoke(new Action(ProcessQueue), DispatcherPriority.Background);
            }
        }
    }

    private void Build(bool fade)
    {
        if (IsContentLoaded)
        {
            return;
        }

        SetValue(IsContentLoadedPropertyKey, true);
        DetachScroll();
        if (_savedMinHeight != null)
        {
            if (_savedMinHeight == DependencyProperty.UnsetValue)
            {
                ClearValue(MinHeightProperty);
            }
            else
            {
                SetValue(MinHeightProperty, _savedMinHeight);
            }

            _savedMinHeight = null;
        }
        if (DeferredTemplate?.LoadContent() is not { } root)
        {
            return;
        }

        Content = root;
        if (fade && AnimationAssist.IsEnabled && root is UIElement element)
        {
            element.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(150))
            {
                FillBehavior = FillBehavior.Stop
            });
        }
    }

    private static ScrollViewer? FindScrollViewer(DependencyObject element)
    {
        for (var parent = VisualTreeHelper.GetParent(element); parent != null; parent = VisualTreeHelper.GetParent(parent))
        {
            if (parent is ScrollViewer viewer)
            {
                return viewer;
            }
        }

        return null;
    }
}
