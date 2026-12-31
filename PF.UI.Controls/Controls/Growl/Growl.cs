using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using PF.UI.Shared.Data;

using PF.UI.Shared.Tools;
using PF.UI.Shared.Tools.Extension;


namespace PF.UI.Controls;

/// <summary>
///     消息提醒
/// </summary>
[TemplatePart(Name = ElementPanelMore, Type = typeof(Panel))]
[TemplatePart(Name = ElementGridMain, Type = typeof(Grid))]
[TemplatePart(Name = ElementButtonClose, Type = typeof(Button))]
public class Growl : Control
{
    private const string ElementPanelMore = "PART_PanelMore";
    private const string ElementGridMain = "PART_GridMain";
    private const string ElementButtonClose = "PART_ButtonClose";
    private const int MinWaitTime = 2;

    /// <summary>加在 Panel 上：把它作为 Growl 消息的容器。</summary>
    public static readonly DependencyProperty GrowlParentProperty = DependencyProperty.RegisterAttached(
        "GrowlParent", typeof(bool), typeof(Growl), new PropertyMetadata(ValueBoxes.FalseBox, (o, args) =>
        {
            if ((bool) args.NewValue && o is Panel panel)
            {
                SetGrowlPanel(panel);
            }
        }));
    /// <summary>新消息的加入方式。</summary>
    public static readonly DependencyProperty ShowModeProperty = DependencyProperty.RegisterAttached(
        "ShowMode", typeof(GrowlShowMode), typeof(Growl),
        new FrameworkPropertyMetadata(default(GrowlShowMode), FrameworkPropertyMetadataOptions.Inherits));
    public static readonly DependencyProperty ShowDateTimeProperty = DependencyProperty.Register(
        nameof(ShowDateTime), typeof(bool), typeof(Growl), new PropertyMetadata(ValueBoxes.TrueBox));
    public static readonly DependencyProperty MessageProperty = DependencyProperty.Register(
        nameof(Message), typeof(string), typeof(Growl), new PropertyMetadata(default(string)));
    public static readonly DependencyProperty TimeProperty = DependencyProperty.Register(
        nameof(Time), typeof(DateTime), typeof(Growl), new PropertyMetadata(default(DateTime)));
    public static readonly DependencyProperty IconProperty = DependencyProperty.Register(
        nameof(Icon), typeof(Geometry), typeof(Growl), new PropertyMetadata(default(Geometry)));
    public static readonly DependencyProperty IconBrushProperty = DependencyProperty.Register(
        nameof(IconBrush), typeof(Brush), typeof(Growl), new PropertyMetadata(default(Brush)));
    public static readonly DependencyProperty TypeProperty = DependencyProperty.Register(
        nameof(Type), typeof(InfoType), typeof(Growl), new PropertyMetadata(default(InfoType)));
    /// <summary>消息标记：带同一标记发出的消息只显示在对应的容器里。</summary>
    public static readonly DependencyProperty TokenProperty = DependencyProperty.RegisterAttached(
        "Token", typeof(string), typeof(Growl), new PropertyMetadata(default(string), OnTokenChanged));
    /// <summary>询问消息中取消按钮的文字。</summary>
    public static readonly DependencyProperty CancelStrProperty = DependencyProperty.Register(
        nameof(CancelStr), typeof(string), typeof(Growl), new PropertyMetadata(default(string)));
    /// <summary>询问消息中确认按钮的文字。</summary>
    public static readonly DependencyProperty ConfirmStrProperty = DependencyProperty.Register(
        nameof(ConfirmStr), typeof(string), typeof(Growl), new PropertyMetadata(default(string)));
    private static readonly DependencyProperty IsCreatedAutomaticallyProperty = DependencyProperty.RegisterAttached(
        "IsCreatedAutomatically", typeof(bool), typeof(Growl), new PropertyMetadata(ValueBoxes.FalseBox));

    /// <summary>同一个面板里最多几条通知用玻璃：每条都要取一次页面的画面，同时弹出很多条时其余的用普通底色。</summary>
    private const int MaxGlassCount = 3;

    private static readonly DependencyPropertyKey IsGlassPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(IsGlass), typeof(bool), typeof(Growl), new PropertyMetadata(ValueBoxes.FalseBox));

    public static readonly DependencyProperty IsGlassProperty = IsGlassPropertyKey.DependencyProperty;

    /// <summary>
    ///     这条通知正以液态玻璃为底（模板据此去掉自己的底色）。控件质感是液态玻璃、通知显示在窗口的默认位置时才会用；
    ///     桌面通知是单独的窗口，用 Token 放进页面里的面板被页面包着，都取不到背后的画面，仍是普通底色。
    /// </summary>
    public bool IsGlass => (bool) GetValue(IsGlassProperty);

    private LiquidGlass _glass;

    private static GrowlWindow GrowlWindow;
    private static readonly Dictionary<string, Panel> PanelDic = new();

    /// <summary>
    ///     已挂上 Closed 事件的窗口。窗口关闭时把它里面登记的面板从 <see cref="PanelDic"/> 移除，
    ///     避免静态字典一直持有已关闭的窗口，后面的提示也不会再显示到看不见的面板上。
    /// </summary>
    private static readonly HashSet<System.Windows.Window> TrackedWindows = new();

    /// <summary>还没加载、等 Loaded 后再找所属窗口的面板。</summary>
    private static readonly HashSet<Panel> PanelsWaitingForWindow = new();

    private Panel _panelMore;
    private Grid _gridMain;
    private Button _buttonClose;
    private bool _showCloseButton;
    private bool _staysOpen;
    private int _waitTime = 6;

    /// <summary>
    ///     计数
    /// </summary>
    private int _tickCount;

    /// <summary>
    ///     关闭计时器
    /// </summary>
    private DispatcherTimer _timerClose;

    private bool _isClosing;

    /// <summary>
    ///     消息容器
    /// </summary>
    public static Panel GrowlPanel { get; set; }

    public InfoType Type
    {
        get => (InfoType) GetValue(TypeProperty);
        set => SetValue(TypeProperty, value);
    }

    public bool ShowDateTime
    {
        get => (bool) GetValue(ShowDateTimeProperty);
        set => SetValue(ShowDateTimeProperty, ValueBoxes.BooleanBox(value));
    }

    public string Message
    {
        get => (string) GetValue(MessageProperty);
        set => SetValue(MessageProperty, value);
    }

    public DateTime Time
    {
        get => (DateTime) GetValue(TimeProperty);
        set => SetValue(TimeProperty, value);
    }

    public Geometry Icon
    {
        get => (Geometry) GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    public Brush IconBrush
    {
        get => (Brush) GetValue(IconBrushProperty);
        set => SetValue(IconBrushProperty, value);
    }

    public string CancelStr
    {
        get => (string) GetValue(CancelStrProperty);
        set => SetValue(CancelStrProperty, value);
    }

    public string ConfirmStr
    {
        get => (string) GetValue(ConfirmStrProperty);
        set => SetValue(ConfirmStrProperty, value);
    }

    private Func<bool, bool> ActionBeforeClose { get; set; }

    public Growl()
    {
        CommandBindings.Add(new CommandBinding(ControlCommands.Close, ButtonClose_OnClick));
        CommandBindings.Add(new CommandBinding(ControlCommands.Cancel, ButtonCancel_OnClick));
        CommandBindings.Add(new CommandBinding(ControlCommands.Confirm, ButtonOk_OnClick));
    }

    public static void Register(string token, Panel panel)
    {
        if (string.IsNullOrEmpty(token) || panel == null) return;
        PanelDic[token] = panel;
        InitGrowlPanel(panel);
        TrackOwnerWindow(panel);
    }

    private static void TrackOwnerWindow(Panel panel)
    {
        if (Window.GetWindow(panel) is { } window)
        {
            TrackWindow(window);
            return;
        }

        if (!PanelsWaitingForWindow.Add(panel)) return;

        void OnLoaded(object sender, RoutedEventArgs e)
        {
            panel.Loaded -= OnLoaded;
            PanelsWaitingForWindow.Remove(panel);
            if (Window.GetWindow(panel) is { } w)
            {
                TrackWindow(w);
            }
        }

        panel.Loaded += OnLoaded;
    }

    private static void TrackWindow(System.Windows.Window window)
    {
        if (TrackedWindows.Add(window))
        {
            window.Closed += OwnerWindow_Closed;
        }
    }

    private static void OwnerWindow_Closed(object sender, EventArgs e)
    {
        if (sender is not System.Windows.Window window) return;

        window.Closed -= OwnerWindow_Closed;
        TrackedWindows.Remove(window);

        foreach (var item in PanelDic.Where(item => ReferenceEquals(Window.GetWindow(item.Value), window)).ToList())
        {
            Clear(item.Value);
            Unregister(item.Key, item.Value);
        }

        // 自动创建的默认面板也在这个窗口上：丢掉它，下次提示在当时的活动窗口上重新创建
        if (GrowlPanel != null && ReferenceEquals(Window.GetWindow(GrowlPanel), window))
        {
            Clear(GrowlPanel);
            GrowlPanel = null;
        }
    }

    public static void Unregister(string token, Panel panel)
    {
        if (string.IsNullOrEmpty(token) || panel == null) return;

        if (PanelDic.ContainsKey(token))
        {
            if (ReferenceEquals(PanelDic[token], panel))
            {
                PanelDic.Remove(token);
                panel.ContextMenu = null;
                panel.SetCurrentValue(PanelElement.FluidMoveBehaviorProperty, DependencyProperty.UnsetValue);
            }
        }
    }

    public static void Unregister(Panel panel)
    {
        if (panel == null) return;
        var first = PanelDic.FirstOrDefault(item => ReferenceEquals(panel, item.Value));
        if (!string.IsNullOrEmpty(first.Key))
        {
            PanelDic.Remove(first.Key);
            panel.ContextMenu = null;
            panel.SetCurrentValue(PanelElement.FluidMoveBehaviorProperty, DependencyProperty.UnsetValue);
        }
    }

    public static void Unregister(string token)
    {
        if (string.IsNullOrEmpty(token)) return;

        if (PanelDic.ContainsKey(token))
        {
            var panel = PanelDic[token];
            PanelDic.Remove(token);
            panel.ContextMenu = null;
            panel.SetCurrentValue(PanelElement.FluidMoveBehaviorProperty, DependencyProperty.UnsetValue);
        }
    }

    protected override void OnMouseEnter(MouseEventArgs e)
    {
        base.OnMouseEnter(e);

        _buttonClose.Show(_showCloseButton);
    }

    protected override void OnMouseLeave(MouseEventArgs e)
    {
        base.OnMouseLeave(e);

        _buttonClose.Collapse();
    }

    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        _panelMore = GetTemplateChild(ElementPanelMore) as Panel;
        _gridMain = GetTemplateChild(ElementGridMain) as Grid;
        _buttonClose = GetTemplateChild(ElementButtonClose) as Button;

        // 弹出层材质：开启时模板换成半透明底和高光描边（Growl 存在时间短，按出现时的开关决定）
        PopupMaterial.SetIsActive(this, PopupMaterial.ShouldUse(this));

        CheckNull();
        UpdateGlass();
        Update();
    }

    private void UpdateGlass()
    {
        var backdrop = GetGlassBackdrop();
        SetValue(IsGlassPropertyKey, ValueBoxes.BooleanBox(backdrop != null));
        if (backdrop == null)
        {
            _glass = null;
            return;
        }

        _glass = new LiquidGlass
        {
            Backdrop = backdrop,
            CornerRadius = 14,
            BezelWidth = 14,
            Refraction = 26,
            BlurRadius = 6,
            // 文字要看得清，着色要浓
            TintOpacity = 0.72
        };
        Grid.SetRowSpan(_glass, 2);
        Grid.SetColumnSpan(_glass, 3);
        _gridMain.Children.Insert(0, _glass);
    }

    /// <summary>通知在窗口的装饰层里时，背后就是装饰层旁边的整个页面。</summary>
    private FrameworkElement GetGlassBackdrop()
    {
        if (!LiquidGlassSupport.IsActive || DesignerHelper.IsInDesignMode
            || Parent is Panel panel && panel.Children.OfType<Growl>().Count(growl => growl != this && growl._glass != null) >= MaxGlassCount
            || VisualHelper.GetParent<AdornerLayer>(this) is not { } layer)
        {
            return null;
        }

        return (VisualTreeHelper.GetParent(layer) as AdornerDecorator)?.Child as FrameworkElement;
    }

    /// <summary>有通知进出时整列都在用 RenderTransform 移动，玻璃里的画面要跟着换。</summary>
    private static void FollowMotion(Panel panel)
    {
        foreach (var growl in panel.Children.OfType<Growl>())
        {
            growl._glass?.FollowMotion(TimeSpan.FromMilliseconds(700));
        }
    }

    private void CheckNull()
    {
        if (_panelMore == null || _gridMain == null || _buttonClose == null) throw new Exception();
    }

    private static void OnTokenChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is Panel panel)
        {
            if (e.NewValue == null)
            {
                Unregister(panel);
            }
            else
            {
                Register(e.NewValue.ToString(), panel);
            }
        }
    }

    public static void SetToken(DependencyObject element, string value) => element.SetValue(TokenProperty, value);

    public static string GetToken(DependencyObject element) => (string) element.GetValue(TokenProperty);

    public static void SetShowMode(DependencyObject element, GrowlShowMode value) => element.SetValue(ShowModeProperty, value);

    public static GrowlShowMode GetShowMode(DependencyObject element) => (GrowlShowMode) element.GetValue(ShowModeProperty);

    public static void SetGrowlParent(DependencyObject element, bool value) => element.SetValue(GrowlParentProperty, ValueBoxes.BooleanBox(value));

    public static bool GetGrowlParent(DependencyObject element) => (bool) element.GetValue(GrowlParentProperty);

    private static void SetIsCreatedAutomatically(DependencyObject element, bool value) => element.SetValue(IsCreatedAutomaticallyProperty, ValueBoxes.BooleanBox(value));

    private static bool GetIsCreatedAutomatically(DependencyObject element) => (bool) element.GetValue(IsCreatedAutomaticallyProperty);

    /// <summary>
    ///     开始计时器
    /// </summary>
    private void StartTimer()
    {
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
            if (_tickCount >= _waitTime)
            {
                Close(true);
            }
        };
        _timerClose.Start();
    }

    /// <summary>
    ///     消息容器
    /// </summary>
    /// <param name="panel"></param>
    private static void SetGrowlPanel(Panel panel)
    {
        GrowlPanel = panel;
        InitGrowlPanel(panel);
    }

    private static void InitGrowlPanel(Panel panel)
    {
        if (panel == null) return;

        var menuItem = new MenuItem();
        menuItem.SetResourceReference(HeaderedItemsControl.HeaderProperty, "Lang.CloseAll");
       

        menuItem.Click += (s, e) =>
        {
            foreach (var item in panel.Children.OfType<Growl>())
            {
                item.Close(false);
            }
        };
        panel.ContextMenu = new ContextMenu
        {
            Items =
            {
                menuItem
            }
        };

        PanelElement.SetFluidMoveBehavior(panel, ResourceHelper.GetResourceInternal<FluidMoveBehavior>(ResourceToken.BehaviorXY400));
    }

    private void Update()
    {
        if (DesignerHelper.IsInDesignMode) return;

        if (Type == InfoType.Ask)
        {
            _panelMore.IsEnabled = true;
            _panelMore.Show();
        }

        var transform = new TranslateTransform
        {
            X = FlowDirection == FlowDirection.LeftToRight ? MaxWidth : -MaxWidth
        };
        _gridMain.RenderTransform = transform;
        transform.BeginAnimation(TranslateTransform.XProperty, AnimationHelper.CreateAnimation(0));
        if (Parent is Panel panel) FollowMotion(panel);
        if (!_staysOpen) StartTimer();
    }

    private static void ShowInternal(Panel panel, UIElement growl)
    {
        if (panel is null)
        {
            return;
        }

        if (GetShowMode(panel) == GrowlShowMode.Prepend)
        {
            panel.Children.Insert(0, growl);
        }
        else
        {
            panel.Children.Add(growl);
        }
    }

    private static void ShowGlobal(GrowlInfo growlInfo)
    {
        Application.Current.Dispatcher?.Invoke(
#if NET40
            new Action(
#endif
                () =>
                {
                    if (GrowlWindow == null)
                    {
                        GrowlWindow = new GrowlWindow();
                    // 被用户或程序直接关掉（Alt+F4 等）后要重新创建，对已关闭的窗口 Show 会抛异常
                    GrowlWindow.Closed += (s, _) =>
                    {
                        if (s is not GrowlWindow closed || !ReferenceEquals(closed, GrowlWindow)) return;
                        Clear(closed.GrowlPanel);
                        GrowlWindow = null;
                    };
                        GrowlWindow.Show();
                        InitGrowlPanel(GrowlWindow.GrowlPanel);
                        GrowlWindow.Init();
                    }

                    GrowlWindow.Show(true);

                    var ctl = new Growl
                    {
                        Message = growlInfo.Message,
                        Time = DateTime.Now,
                        Icon = ResourceHelper.GetResource<Geometry>(growlInfo.IconKey) ?? growlInfo.Icon,
                        IconBrush = ResourceHelper.GetResource<Brush>(growlInfo.IconBrushKey) ?? growlInfo.IconBrush,
                        _showCloseButton = growlInfo.ShowCloseButton,
                        ActionBeforeClose = growlInfo.ActionBeforeClose,
                        _staysOpen = growlInfo.StaysOpen,
                        ShowDateTime = growlInfo.ShowDateTime,
                        ConfirmStr = growlInfo.ConfirmStr,
                        CancelStr = growlInfo.CancelStr,
                        Type = growlInfo.Type,
                        _waitTime = Math.Max(growlInfo.WaitTime, MinWaitTime),
                        FlowDirection = growlInfo.FlowDirection
                    };

                    ShowInternal(GrowlWindow.GrowlPanel, ctl);
                }
#if NET40
            )
#endif
        );
    }

    /// <summary>
    ///     显示信息
    /// </summary>
    /// <param name="growlInfo"></param>
    private static void Show(GrowlInfo growlInfo)
    {
        (Application.Current.Dispatcher ?? growlInfo.Dispatcher)?.Invoke(
#if NET40
            new Action(
#endif
                () =>
                {
                    var ctl = new Growl
                    {
                        Message = growlInfo.Message,
                        Time = DateTime.Now,
                        Icon = ResourceHelper.GetResource<Geometry>(growlInfo.IconKey) ?? growlInfo.Icon,
                        IconBrush = ResourceHelper.GetResource<Brush>(growlInfo.IconBrushKey) ?? growlInfo.IconBrush,
                        _showCloseButton = growlInfo.ShowCloseButton,
                        ActionBeforeClose = growlInfo.ActionBeforeClose,
                        _staysOpen = growlInfo.StaysOpen,
                        ShowDateTime = growlInfo.ShowDateTime,
                        ConfirmStr = growlInfo.ConfirmStr,
                        CancelStr = growlInfo.CancelStr,
                        Type = growlInfo.Type,
                        _waitTime = Math.Max(growlInfo.WaitTime, MinWaitTime)
                    };

                    if (!string.IsNullOrEmpty(growlInfo.Token))
                    {
                        if (PanelDic.TryGetValue(growlInfo.Token, out var panel))
                        {
                            ShowInternal(panel, ctl);
                        }
                    }
                    else
                    {
                        // 默认面板所在窗口已关闭（没有走 Closed 事件的情况）时重新创建。
                        // 看外面的滚动区：面板要等排版后才进可视树，看它自己的话，连着弹出几条时会以为窗口关了，每条各建一个面板、叠在一起
                        if (GrowlPanel != null && GetIsCreatedAutomatically(GrowlPanel)
                            && PresentationSource.FromVisual(GrowlPanel.Parent as Visual ?? GrowlPanel) == null)
                        {
                            GrowlPanel = null;
                        }

                        // GrowlPanel is null, we create it automatically
                        GrowlPanel ??= CreateDefaultPanel();
                        ShowInternal(GrowlPanel, ctl);
                    }
                }
#if NET40
            )
#endif
        );
    }

    private static Panel CreateDefaultPanel()
    {
        var window = WindowHelper.GetActiveWindow();
        FrameworkElement element = window;
        if (window != null)
        {
            TrackWindow(window);
        }

        var decorator = VisualHelper.GetChild<AdornerDecorator>(element);

        if (decorator != null)
        {
            var layer = decorator.AdornerLayer;
            if (layer != null)
            {
                var panel = new StackPanel
                {
                    VerticalAlignment = VerticalAlignment.Top
                };

                InitGrowlPanel(panel);
                SetIsCreatedAutomatically(panel, true);

                var scrollViewer = new ScrollViewer
                {
                    HorizontalAlignment = HorizontalAlignment.Right,
                    VerticalScrollBarVisibility = ScrollBarVisibility.Hidden,
                    IsInertiaEnabled = true,
                    IsPenetrating = true,
                    Content = panel
                };

                var container = new AdornerContainer(layer)
                {
                    Child = scrollViewer
                };

                layer.Add(container);

                return panel;
            }
        }

        return null;
    }

    private static void RemoveDefaultPanel(Panel panel)
    {
        // 从面板自己所在的 AdornerLayer 移除，而不是当前活动窗口的（两者可能不是同一个窗口）
        var adorner = VisualHelper.GetParent<Adorner>(panel);
        if (adorner != null && VisualTreeHelper.GetParent(adorner) is AdornerLayer layer)
        {
            layer.Remove(adorner);
        }
    }

    private static void InitGrowlInfo(ref GrowlInfo growlInfo, InfoType infoType)
    {
        if (growlInfo == null) throw new ArgumentNullException(nameof(growlInfo));
        growlInfo.Type = infoType;

        switch (infoType)
        {
            case InfoType.Success:
                if (!growlInfo.IsCustom)
                {
                    growlInfo.IconKey = ResourceToken.SuccessGeometry;
                    growlInfo.IconBrushKey = ResourceToken.SuccessBrush;
                }
                else
                {
                    growlInfo.IconKey ??= ResourceToken.SuccessGeometry;
                    growlInfo.IconBrushKey ??= ResourceToken.SuccessBrush;
                }
                break;
            case InfoType.Info:
                if (!growlInfo.IsCustom)
                {
                    growlInfo.IconKey = ResourceToken.InfoGeometry;
                    growlInfo.IconBrushKey = ResourceToken.InfoBrush;
                }
                else
                {
                    growlInfo.IconKey ??= ResourceToken.InfoGeometry;
                    growlInfo.IconBrushKey ??= ResourceToken.InfoBrush;
                }
                break;
            case InfoType.Warning:
                if (!growlInfo.IsCustom)
                {
                    growlInfo.IconKey = ResourceToken.WarningGeometry;
                    growlInfo.IconBrushKey = ResourceToken.WarningBrush;
                }
                else
                {
                    growlInfo.IconKey ??= ResourceToken.WarningGeometry;
                    growlInfo.IconBrushKey ??= ResourceToken.WarningBrush;
                }
                break;
            case InfoType.Error:
                if (!growlInfo.IsCustom)
                {
                    growlInfo.IconKey = ResourceToken.ErrorGeometry;
                    growlInfo.IconBrushKey = ResourceToken.DangerBrush;
                    growlInfo.StaysOpen = true;
                }
                else
                {
                    growlInfo.IconKey ??= ResourceToken.ErrorGeometry;
                    growlInfo.IconBrushKey ??= ResourceToken.DangerBrush;
                }
                break;
            case InfoType.Fatal:
                if (!growlInfo.IsCustom)
                {
                    growlInfo.IconKey = ResourceToken.FatalGeometry;
                    growlInfo.IconBrushKey = ResourceToken.PrimaryTextBrush;
                    growlInfo.StaysOpen = true;
                    growlInfo.ShowCloseButton = false;
                }
                else
                {
                    growlInfo.IconKey ??= ResourceToken.FatalGeometry;
                    growlInfo.IconBrushKey ??= ResourceToken.PrimaryTextBrush;
                }
                break;
            case InfoType.Ask:
                growlInfo.StaysOpen = true;
                growlInfo.ShowCloseButton = false;
                if (!growlInfo.IsCustom)
                {
                    growlInfo.IconKey = ResourceToken.AskGeometry;
                    growlInfo.IconBrushKey = ResourceToken.AccentBrush;
                }
                else
                {
                    growlInfo.IconKey ??= ResourceToken.AskGeometry;
                    growlInfo.IconBrushKey ??= ResourceToken.AccentBrush;
                }
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(infoType), infoType, null);
        }
    }

    /// <summary>
    ///     成功
    /// </summary>
    /// <param name="message"></param>
    /// <param name="token"></param>
    public static void Success(string message, string token = "") => Success(new GrowlInfo
    {
        Message = message,
        Token = token
    });

    /// <summary>
    ///     成功
    /// </summary>
    /// <param name="growlInfo"></param>
    public static void Success(GrowlInfo growlInfo)
    {
        InitGrowlInfo(ref growlInfo, InfoType.Success);
        Show(growlInfo);
    }

    /// <summary>
    ///     成功
    /// </summary>
    /// <param name="message"></param>
    public static void SuccessGlobal(string message) => SuccessGlobal(new GrowlInfo
    {
        Message = message
    });

    /// <summary>
    ///     成功
    /// </summary>
    /// <param name="growlInfo"></param>
    public static void SuccessGlobal(GrowlInfo growlInfo)
    {
        InitGrowlInfo(ref growlInfo, InfoType.Success);
        ShowGlobal(growlInfo);
    }

    /// <summary>
    ///     消息
    /// </summary>
    /// <param name="message"></param>
    /// <param name="token"></param>
    public static void Info(string message, string token = "") => Info(new GrowlInfo
    {
        Message = message,
        Token = token
    });

    /// <summary>
    ///     消息
    /// </summary>
    /// <param name="growlInfo"></param>
    public static void Info(GrowlInfo growlInfo)
    {
        InitGrowlInfo(ref growlInfo, InfoType.Info);
        Show(growlInfo);
    }

    /// <summary>
    ///     消息
    /// </summary>
    /// <param name="message"></param>
    public static void InfoGlobal(string message) => InfoGlobal(new GrowlInfo
    {
        Message = message
    });

    /// <summary>
    ///     消息
    /// </summary>
    /// <param name="growlInfo"></param>
    public static void InfoGlobal(GrowlInfo growlInfo)
    {
        InitGrowlInfo(ref growlInfo, InfoType.Info);
        ShowGlobal(growlInfo);
    }

    /// <summary>
    ///     警告
    /// </summary>
    /// <param name="message"></param>
    /// <param name="token"></param>
    public static void Warning(string message, string token = "") => Warning(new GrowlInfo
    {
        Message = message,
        Token = token
    });

    /// <summary>
    ///     警告
    /// </summary>
    /// <param name="growlInfo"></param>
    public static void Warning(GrowlInfo growlInfo)
    {
        InitGrowlInfo(ref growlInfo, InfoType.Warning);
        Show(growlInfo);
    }

    /// <summary>
    ///     警告
    /// </summary>
    /// <param name="message"></param>
    public static void WarningGlobal(string message) => WarningGlobal(new GrowlInfo
    {
        Message = message
    });

    /// <summary>
    ///     警告
    /// </summary>
    /// <param name="growlInfo"></param>
    public static void WarningGlobal(GrowlInfo growlInfo)
    {
        InitGrowlInfo(ref growlInfo, InfoType.Warning);
        ShowGlobal(growlInfo);
    }

    /// <summary>
    ///     错误
    /// </summary>
    /// <param name="message"></param>
    /// <param name="token"></param>
    public static void Error(string message, string token = "") => Error(new GrowlInfo
    {
        Message = message,
        Token = token
    });

    /// <summary>
    ///     错误
    /// </summary>
    /// <param name="growlInfo"></param>
    public static void Error(GrowlInfo growlInfo)
    {
        InitGrowlInfo(ref growlInfo, InfoType.Error);
        Show(growlInfo);
    }

    /// <summary>
    ///     错误
    /// </summary>
    /// <param name="message"></param>
    public static void ErrorGlobal(string message) => ErrorGlobal(new GrowlInfo
    {
        Message = message
    });

    /// <summary>
    ///     错误
    /// </summary>
    /// <param name="growlInfo"></param>
    public static void ErrorGlobal(GrowlInfo growlInfo)
    {
        InitGrowlInfo(ref growlInfo, InfoType.Error);
        ShowGlobal(growlInfo);
    }

    /// <summary>
    ///     严重
    /// </summary>
    /// <param name="message"></param>
    /// <param name="token"></param>
    public static void Fatal(string message, string token = "") => Fatal(new GrowlInfo
    {
        Message = message,
        Token = token
    });

    /// <summary>
    ///     严重
    /// </summary>
    /// <param name="growlInfo"></param>
    public static void Fatal(GrowlInfo growlInfo)
    {
        InitGrowlInfo(ref growlInfo, InfoType.Fatal);
        Show(growlInfo);
    }

    /// <summary>
    ///     严重
    /// </summary>
    /// <param name="message"></param>
    public static void FatalGlobal(string message) => FatalGlobal(new GrowlInfo
    {
        Message = message
    });

    /// <summary>
    ///     严重
    /// </summary>
    /// <param name="growlInfo"></param>
    public static void FatalGlobal(GrowlInfo growlInfo)
    {
        InitGrowlInfo(ref growlInfo, InfoType.Fatal);
        ShowGlobal(growlInfo);
    }

    /// <summary>
    ///     询问
    /// </summary>
    /// <param name="message"></param>
    /// <param name="actionBeforeClose"></param>
    /// <param name="token"></param>
    public static void Ask(string message, Func<bool, bool> actionBeforeClose, string token = "") => Ask(new GrowlInfo
    {
        Message = message,
        ActionBeforeClose = actionBeforeClose,
        Token = token
    });

    /// <summary>
    ///     询问
    /// </summary>
    /// <param name="growlInfo"></param>
    public static void Ask(GrowlInfo growlInfo)
    {
        InitGrowlInfo(ref growlInfo, InfoType.Ask);
        Show(growlInfo);
    }

    /// <summary>
    ///     询问
    /// </summary>
    /// <param name="message"></param>
    /// <param name="actionBeforeClose"></param>
    public static void AskGlobal(string message, Func<bool, bool> actionBeforeClose) => AskGlobal(new GrowlInfo
    {
        Message = message,
        ActionBeforeClose = actionBeforeClose
    });

    /// <summary>
    ///     询问
    /// </summary>
    /// <param name="growlInfo"></param>
    public static void AskGlobal(GrowlInfo growlInfo)
    {
        InitGrowlInfo(ref growlInfo, InfoType.Ask);
        ShowGlobal(growlInfo);
    }

    private void ButtonClose_OnClick(object sender, RoutedEventArgs e) => Close(false);

    /// <summary>
    ///     关闭
    /// </summary>
    private void Close(bool invokeParam)
    {
        // 已在关闭中就不再处理：双击确认或"点击 + 计时器"同时触发时，回调只能执行一次
        if (_isClosing)
        {
            return;
        }

        if (ActionBeforeClose?.Invoke(invokeParam) == false)
        {
            return;
        }

        _isClosing = true;

        _timerClose?.Stop();
        var transform = new TranslateTransform();
        _gridMain.RenderTransform = transform;
        var animation = AnimationHelper.CreateAnimation(FlowDirection == FlowDirection.LeftToRight ? ActualWidth : -ActualWidth);
        animation.Completed += (s, e) =>
        {
            if (Parent is Panel panel)
            {
                panel.Children.Remove(this);
                FollowMotion(panel);

                if (GrowlWindow != null && ReferenceEquals(panel, GrowlWindow.GrowlPanel))
                {
                    if (GrowlWindow.GrowlPanel.Children.Count == 0)
                    {
                        GrowlWindow.Close();
                        GrowlWindow = null;
                    }
                }
                else if (ReferenceEquals(panel, GrowlPanel))
                {
                    if (GrowlPanel.Children.Count == 0 && GetIsCreatedAutomatically(GrowlPanel))
                    {
                        // If the count of children is zero, we need to remove the panel, provided that the panel was created automatically  
                        RemoveDefaultPanel(GrowlPanel);
                        GrowlPanel = null;
                    }
                }
            }
        };
        transform.BeginAnimation(TranslateTransform.XProperty, animation);
        _glass?.FollowMotion(TimeSpan.FromMilliseconds(400));
    }

    /// <summary>
    ///     清除
    /// </summary>
    /// <param name="token"></param>
    public static void Clear(string token = "")
    {
        if (!string.IsNullOrEmpty(token))
        {
            if (PanelDic.TryGetValue(token, out var panel))
            {
                Clear(panel);
            }
        }
        else
        {
            Clear(GrowlPanel);
        }
    }

    /// <summary>
    ///     清除
    /// </summary>
    /// <param name="panel"></param>
    private static void Clear(Panel panel)
    {
        if (panel == null) return;

        // 先停计时器：否则到点后还会以“确认”调用 ActionBeforeClose
        foreach (var item in panel.Children.OfType<Growl>())
        {
            item._isClosing = true;
            item._timerClose?.Stop();
        }

        panel.Children.Clear();
    }

    /// <summary>
    ///     清除
    /// </summary>
    public static void ClearGlobal()
    {
        if (GrowlWindow == null) return;
        Clear(GrowlWindow.GrowlPanel);
        GrowlWindow.Close();
        GrowlWindow = null;
    }

    private void ButtonCancel_OnClick(object sender, RoutedEventArgs e) => Close(false);

    private void ButtonOk_OnClick(object sender, RoutedEventArgs e) => Close(true);
}
