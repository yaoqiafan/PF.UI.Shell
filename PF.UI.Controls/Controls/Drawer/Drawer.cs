using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using PF.UI.Shared.Data;

using PF.UI.Shared.Tools;


namespace PF.UI.Controls;

[ContentProperty("Content")]
public class Drawer : FrameworkElement
{
    private Storyboard _storyboard;

    private AdornerContainer _container;

    private ContentControl _animationControl;

    private TranslateTransform _translateTransform;

    private double _animationLength;

    private string _animationPropertyName;

    private FrameworkElement _maskElement;

    private AdornerLayer _layer;

    private UIElement _contentElement;

    private Point _contentRenderTransformOrigin;

    static Drawer()
    {
        DataContextProperty.OverrideMetadata(typeof(Drawer), new FrameworkPropertyMetadata(DataContextPropertyChanged));
    }

    public Drawer()
    {
        Loaded += Drawer_Loaded;
        Unloaded += (_, _) => CloseImmediately();
    }

    private void Drawer_Loaded(object sender, RoutedEventArgs e)
    {
        if (IsOpen)
        {
            OnIsOpenChanged(true);
        }

        Loaded -= Drawer_Loaded;
    }

    private static void DataContextPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((Drawer) d).OnDataContextPropertyChanged(e);

    private void OnDataContextPropertyChanged(DependencyPropertyChangedEventArgs e) => UpdateDataContext(_animationControl, e.OldValue, e.NewValue);

    public static readonly RoutedEvent OpenedEvent =
        EventManager.RegisterRoutedEvent("Opened", RoutingStrategy.Bubble,
            typeof(RoutedEventHandler), typeof(Drawer));

    public event RoutedEventHandler Opened
    {
        add => AddHandler(OpenedEvent, value);
        remove => RemoveHandler(OpenedEvent, value);
    }

    public static readonly RoutedEvent ClosedEvent =
        EventManager.RegisterRoutedEvent("Closed", RoutingStrategy.Bubble,
            typeof(RoutedEventHandler), typeof(Drawer));

    public event RoutedEventHandler Closed
    {
        add => AddHandler(ClosedEvent, value);
        remove => RemoveHandler(ClosedEvent, value);
    }

    public static readonly DependencyProperty IsOpenProperty = DependencyProperty.Register(
        nameof(IsOpen), typeof(bool), typeof(Drawer), new FrameworkPropertyMetadata(ValueBoxes.FalseBox, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnIsOpenChanged));

    private static void OnIsOpenChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var ctl = (Drawer) d;
        ctl.OnIsOpenChanged((bool) e.NewValue);
    }

    public bool IsOpen
    {
        get => (bool) GetValue(IsOpenProperty);
        set => SetValue(IsOpenProperty, ValueBoxes.BooleanBox(value));
    }

    public static readonly DependencyProperty MaskCanCloseProperty = DependencyProperty.Register(
        nameof(MaskCanClose), typeof(bool), typeof(Drawer), new PropertyMetadata(ValueBoxes.TrueBox));

    public bool MaskCanClose
    {
        get => (bool) GetValue(MaskCanCloseProperty);
        set => SetValue(MaskCanCloseProperty, ValueBoxes.BooleanBox(value));
    }

    public static readonly DependencyProperty ShowMaskProperty = DependencyProperty.Register(
        nameof(ShowMask), typeof(bool), typeof(Drawer), new PropertyMetadata(ValueBoxes.TrueBox));

    public bool ShowMask
    {
        get => (bool) GetValue(ShowMaskProperty);
        set => SetValue(ShowMaskProperty, ValueBoxes.BooleanBox(value));
    }

    public static readonly DependencyProperty DockProperty = DependencyProperty.Register(
        nameof(Dock), typeof(Dock), typeof(Drawer), new PropertyMetadata(default(Dock)));

    public Dock Dock
    {
        get => (Dock) GetValue(DockProperty);
        set => SetValue(DockProperty, value);
    }

    public static readonly DependencyProperty ShowModeProperty = DependencyProperty.Register(
        nameof(ShowMode), typeof(DrawerShowMode), typeof(Drawer), new PropertyMetadata(default(DrawerShowMode)));

    public DrawerShowMode ShowMode
    {
        get => (DrawerShowMode) GetValue(ShowModeProperty);
        set => SetValue(ShowModeProperty, value);
    }

    public static readonly DependencyProperty MaskBrushProperty = DependencyProperty.Register(
        nameof(MaskBrush), typeof(Brush), typeof(Drawer), new PropertyMetadata(default(Brush)));

    public Brush MaskBrush
    {
        get => (Brush) GetValue(MaskBrushProperty);
        set => SetValue(MaskBrushProperty, value);
    }

    public static readonly DependencyProperty ContentProperty = DependencyProperty.Register(
        nameof(Content), typeof(object), typeof(Drawer), new PropertyMetadata(default(object)));

    public object Content
    {
        get => GetValue(ContentProperty);
        set => SetValue(ContentProperty, value);
    }

    public static readonly DependencyProperty IsLiquidGlassProperty = DependencyProperty.Register(
        nameof(IsLiquidGlass), typeof(bool), typeof(Drawer), new PropertyMetadata(ValueBoxes.FalseBox));

    /// <summary>
    ///     抽屉面板用液态玻璃做底，默认 False。打开时控件质感是液态玻璃才有玻璃，其余情况是主题的浮层实底，所以内容自己不要再设背景。
    ///     改动在下次打开时生效。
    /// </summary>
    public bool IsLiquidGlass
    {
        get => (bool) GetValue(IsLiquidGlassProperty);
        set => SetValue(IsLiquidGlassProperty, ValueBoxes.BooleanBox(value));
    }

    // 玻璃底和它里面放内容的容器，没打开 IsLiquidGlass 时都是 null
    private LiquidGlass _glass;
    private ContentControl _glassContent;

    /// <summary>开合动画结束后多跟一会儿，保证最后停下的位置也对准。</summary>
    private static readonly TimeSpan GlassMotion = TimeSpan.FromMilliseconds(500);

    private object CreateGlass()
    {
        _glassContent = new ContentControl { Content = Content, Focusable = false };
        _glass = new LiquidGlass
        {
            Backdrop = LiquidGlassSupport.IsActive ? _contentElement as FrameworkElement : null,
            CornerRadius = 16,
            BezelWidth = 16,
            Refraction = 32,
            BlurRadius = 8,
            TintOpacity = 0.75,
            Child = _glassContent
        };
        _glass.SetResourceReference(LiquidGlass.FallbackBackgroundProperty, "FloatingSurfaceBrush");
        return _glass;
    }

    private void CreateContainer()
    {
        _storyboard = new Storyboard();
        _storyboard.Completed += Storyboard_Completed;

        _translateTransform = new TranslateTransform();
        _animationControl = new ContentControl
        {
            Content = IsLiquidGlass ? CreateGlass() : Content,
            RenderTransform = _translateTransform,
            DataContext = this
        };

        var panel = new SimplePanel
        {
            ClipToBounds = true
        };

        if (ShowMask)
        {
            _maskElement = new Border
            {
                Background = MaskBrush,
                Opacity = 0
            };
            _maskElement.PreviewMouseLeftButtonDown += MaskElement_PreviewMouseLeftButtonDown;
            panel.Children.Add(_maskElement);
        }

        _animationControl.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        var size = _animationControl.DesiredSize;

        switch (Dock)
        {
            case Dock.Left:
                _animationControl.HorizontalAlignment = HorizontalAlignment.Left;
                _animationControl.VerticalAlignment = VerticalAlignment.Stretch;
                _translateTransform.X = -size.Width;
                _animationLength = -size.Width;
                _animationPropertyName = "(UIElement.RenderTransform).(TranslateTransform.X)";
                break;
            case Dock.Top:
                _animationControl.HorizontalAlignment = HorizontalAlignment.Stretch;
                _animationControl.VerticalAlignment = VerticalAlignment.Top;
                _translateTransform.Y = -size.Height;
                _animationLength = -size.Height;
                _animationPropertyName = "(UIElement.RenderTransform).(TranslateTransform.Y)";
                break;
            case Dock.Right:
                _animationControl.HorizontalAlignment = HorizontalAlignment.Right;
                _animationControl.VerticalAlignment = VerticalAlignment.Stretch;
                _translateTransform.X = size.Width;
                _animationLength = size.Width;
                _animationPropertyName = "(UIElement.RenderTransform).(TranslateTransform.X)";
                break;
            case Dock.Bottom:
                _animationControl.HorizontalAlignment = HorizontalAlignment.Stretch;
                _animationControl.VerticalAlignment = VerticalAlignment.Bottom;
                _translateTransform.Y = size.Height;
                _animationLength = size.Height;
                _animationPropertyName = "(UIElement.RenderTransform).(TranslateTransform.Y)";
                break;
            default:
                throw new ArgumentOutOfRangeException();
        }

        _animationControl.DataContext = DataContext;
        _animationControl.CommandBindings.Clear();
        _animationControl.CommandBindings.Add(new CommandBinding(ControlCommands.Close, (s, e) => SetCurrentValue(IsOpenProperty, ValueBoxes.FalseBox)));
        panel.Children.Add(_animationControl);
        _container = new AdornerContainer(_layer)
        {
            Child = panel,
            ClipToBounds = true
        };
    }

    /// <summary>抽屉所在的页面被移出界面（例如切页）：遮罩挂在窗口的装饰层上，不会跟着走，要立刻拿掉。</summary>
    private void CloseImmediately()
    {
        if (_container == null) return;

        _storyboard.Completed -= Storyboard_Completed;
        _storyboard.Stop();
        if (ShowMode is DrawerShowMode.Push or DrawerShowMode.Press)
        {
            _contentElement.RenderTransform = Transform.Identity;
        }

        ReleaseContainer();
        if (IsOpen)
        {
            SetCurrentValue(IsOpenProperty, ValueBoxes.FalseBox);
        }

        RaiseEvent(new RoutedEventArgs(ClosedEvent, this));
    }

    /// <summary>移除容器；下次打开重新创建，期间改过的 Content、Dock、ShowMask、MaskBrush 才会生效。</summary>
    private void ReleaseContainer()
    {
        _contentElement.SetCurrentValue(RenderTransformOriginProperty, _contentRenderTransformOrigin);
        _layer.Remove(_container);
        _animationControl.Content = null;
        if (_glassContent != null)
        {
            // 内容要还回来，下次打开放进新的容器
            _glassContent.Content = null;
            _glass.Backdrop = null;
            _glassContent = null;
            _glass = null;
        }

        _container = null;
        _maskElement = null;
    }

    private void Storyboard_Completed(object sender, EventArgs e)
    {
        if (!IsOpen)
        {
            if (_container == null) return;
            ReleaseContainer();
            RaiseEvent(new RoutedEventArgs(ClosedEvent, this));
        }
        else
        {
            RaiseEvent(new RoutedEventArgs(OpenedEvent, this));
        }
    }

    private void OnIsOpenChanged(bool isOpen)
    {
        if (Content == null || DesignerHelper.IsInDesignMode)
        {
            return;
        }

        if (!isOpen)
        {
            // 关闭时用打开时记下的窗口：此时活动窗口可能是别的窗口，或者一个都没有
            if (_container != null) Animate(false);
            return;
        }

        AdornerDecorator decorator;
        var parent = VisualHelper.GetParent<DrawerContainer>(this);
        if (parent != null)
        {
            _contentElement = parent.Child;
            decorator = parent;
        }
        else
        {
            var window = WindowHelper.GetActiveWindow();
            if (window == null)
            {
                return;
            }

            decorator = VisualHelper.GetChild<AdornerDecorator>(window);
            _contentElement = window.Content as UIElement;
        }

        if (_contentElement == null)
        {
            return;
        }

        // 关闭动画还没播完又打开：沿用原来的容器
        if (_container == null)
        {
            _layer = decorator?.AdornerLayer;
            if (_layer == null)
            {
                return;
            }

            _contentRenderTransformOrigin = _contentElement.RenderTransformOrigin;
            CreateContainer();
        }

        Animate(true);
    }

    private void Animate(bool isOpen)
    {
        // 每次开合都重新组装动画；不清空的话子动画会越积越多，每次 Begin 都重放全部历史动画。
        _storyboard.Children.Clear();

        switch (ShowMode)
        {
            case DrawerShowMode.Push:
                ShowByPush(isOpen);
                break;
            case DrawerShowMode.Press:
                _contentElement.SetCurrentValue(RenderTransformOriginProperty, new Point(0.5, 0.5));
                ShowByPress(isOpen);
                break;
        }

        if (isOpen)
        {
            if (_maskElement != null)
            {
                var maskAnimation = AnimationHelper.CreateAnimation(1);
                Storyboard.SetTarget(maskAnimation, _maskElement);
                Storyboard.SetTargetProperty(maskAnimation, new PropertyPath(OpacityProperty.Name));
                _storyboard.Children.Add(maskAnimation);
            }

            var drawerAnimation = AnimationHelper.CreateAnimation(0);
            Storyboard.SetTarget(drawerAnimation, _animationControl);
            Storyboard.SetTargetProperty(drawerAnimation, new PropertyPath(_animationPropertyName));
            _storyboard.Children.Add(drawerAnimation);
            _layer.Remove(_container);
            _layer.Add(_container);
        }
        else
        {
            if (_maskElement != null)
            {
                var maskAnimation = AnimationHelper.CreateAnimation(0);
                Storyboard.SetTarget(maskAnimation, _maskElement);
                Storyboard.SetTargetProperty(maskAnimation, new PropertyPath(OpacityProperty.Name));
                _storyboard.Children.Add(maskAnimation);
            }

            var drawerAnimation = AnimationHelper.CreateAnimation(_animationLength);
            Storyboard.SetTarget(drawerAnimation, _animationControl);
            Storyboard.SetTargetProperty(drawerAnimation, new PropertyPath(_animationPropertyName));
            _storyboard.Children.Add(drawerAnimation);
        }
        _storyboard.Begin();
        _glass?.FollowMotion(GlassMotion);
    }

    private void ShowByPush(bool isOpen)
    {
        string animationPropertyName;

        switch (Dock)
        {
            case Dock.Left:
            case Dock.Right:
                animationPropertyName = "(UIElement.RenderTransform).(TranslateTransform.X)";
                _contentElement.RenderTransform = new TranslateTransform
                {
                    X = isOpen ? 0 : -_animationLength
                };
                break;
            case Dock.Top:
            case Dock.Bottom:
                animationPropertyName = "(UIElement.RenderTransform).(TranslateTransform.Y)";
                _contentElement.RenderTransform = new TranslateTransform
                {
                    Y = isOpen ? 0 : -_animationLength
                };
                break;
            default:
                throw new ArgumentOutOfRangeException();
        }

        var animation = isOpen
            ? AnimationHelper.CreateAnimation(-_animationLength)
            : AnimationHelper.CreateAnimation(0);
        Storyboard.SetTarget(animation, _contentElement);
        Storyboard.SetTargetProperty(animation, new PropertyPath(animationPropertyName));

        _storyboard.Children.Add(animation);
    }

    private void ShowByPress(bool isOpen)
    {
        _contentElement.RenderTransform = isOpen
            ? new ScaleTransform()
            : new ScaleTransform
            {
                ScaleX = 0.9,
                ScaleY = 0.9
            };

        var animationX = isOpen
            ? AnimationHelper.CreateAnimation(.9)
            : AnimationHelper.CreateAnimation(1);
        Storyboard.SetTarget(animationX, _contentElement);
        Storyboard.SetTargetProperty(animationX, new PropertyPath("(UIElement.RenderTransform).(ScaleTransform.ScaleX)"));

        _storyboard.Children.Add(animationX);

        var animationY = isOpen
            ? AnimationHelper.CreateAnimation(.9)
            : AnimationHelper.CreateAnimation(1);
        Storyboard.SetTarget(animationY, _contentElement);
        Storyboard.SetTargetProperty(animationY, new PropertyPath("(UIElement.RenderTransform).(ScaleTransform.ScaleY)"));

        _storyboard.Children.Add(animationY);
    }

    private void MaskElement_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (MaskCanClose)
        {
            SetCurrentValue(IsOpenProperty, ValueBoxes.FalseBox);
        }
    }

    private void UpdateDataContext(FrameworkElement target, object oldValue, object newValue)
    {
        if (target == null || BindingOperations.GetBindingExpression(target, DataContextProperty) != null) return;
        if (ReferenceEquals(this, target.DataContext) || Equals(oldValue, target.DataContext))
        {
            target.DataContext = newValue ?? this;
        }
    }
}
