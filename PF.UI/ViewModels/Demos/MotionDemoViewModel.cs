using System;
using System.Windows;
using PF.UI.Shared.Tools;

namespace PF.UI.ViewModels.Demos
{
    /// <summary>
    ///     概览 &gt; 动效与质感：按《动效与页面质感 实施计划》分批加入，每批一节。
    ///     第 1 批：全库统一的动画开关 AnimationAssist（Windows「动画效果」+ 远程桌面 + 程序强制关闭）。
    /// </summary>
    public class MotionDemoViewModel : DemoViewModelBase
    {
        /// <summary>重新读取开关状态（改了 Windows 设置后点“刷新”）。不订阅静态事件，免得页面实例被一直引用。</summary>
        public Prism.Commands.DelegateCommand RefreshCommand => new(RaiseStatus);

        /// <summary>强制关闭全部动画（AnimationAssist.ForceDisabled），对比“关闭后直接显示终点 / 循环停在静止帧”。</summary>
        public bool ForceDisabled
        {
            get => AnimationAssist.ForceDisabled;
            set
            {
                if (AnimationAssist.ForceDisabled == value) return;
                AnimationAssist.ForceDisabled = value;
                RaisePropertyChanged();
                RaiseStatus();
            }
        }

        public string StatusText =>
            $"AnimationAssist.IsEnabled = {AnimationAssist.IsEnabled}    " +
            $"Windows 动画效果 = {(SystemParameters.ClientAreaAnimation ? "开" : "关")}    " +
            $"远程桌面 = {(AnimationAssist.IsRemoteSession ? "是" : "否")}    " +
            $"ForceDisabled = {AnimationAssist.ForceDisabled}";

        private void RaiseStatus() => RaisePropertyChanged(nameof(StatusText));

        // ── 第 2 批：展开折叠 / 空状态 ──

        private bool _expandAnimated = true;

        /// <summary>本节的展开动效开关（ExpandAnimation.IsEnabled，设在外层容器上，可继承）。</summary>
        public bool ExpandAnimated
        {
            get => _expandAnimated;
            set => SetProperty(ref _expandAnimated, value);
        }

        /// <summary>空状态演示用的表格数据：清空后显示 Empty（淡入）。</summary>
        public System.Collections.ObjectModel.ObservableCollection<Row> Rows { get; } = CreateRows();

        public Prism.Commands.DelegateCommand ToggleRowsCommand => new(() =>
        {
            if (Rows.Count > 0)
            {
                Rows.Clear();
            }
            else
            {
                foreach (var row in CreateRows()) Rows.Add(row);
            }
        });

        private static System.Collections.ObjectModel.ObservableCollection<Row> CreateRows() => new()
        {
            new Row("WS1-01", "上料", "运行中"),
            new Row("WS1-02", "检测", "待机"),
            new Row("WS2-01", "拉料", "报警")
        };

        public record Row(string Code, string Station, string State);

        // ── 第 4 批：骨架屏 / 对话框快照模糊 / 进度平滑 / 新增行淡入 ──

        private bool _isBusy;

        /// <summary>骨架屏演示：加载中。</summary>
        public bool IsBusy
        {
            get => _isBusy;
            set => SetProperty(ref _isBusy, value);
        }

        private bool _shimmer = true;

        public bool Shimmer
        {
            get => _shimmer;
            set => SetProperty(ref _shimmer, value);
        }

        public Prism.Commands.DelegateCommand SimulateLoadCommand => new(async () =>
        {
            if (IsBusy) return;
            IsBusy = true;
            await System.Threading.Tasks.Task.Delay(2500);
            IsBusy = false;
        });

        public PF.UI.Controls.DialogBackdropMode[] BackdropModes { get; } =
            (PF.UI.Controls.DialogBackdropMode[]) Enum.GetValues(typeof(PF.UI.Controls.DialogBackdropMode));

        private PF.UI.Controls.DialogBackdropMode _backdrop = PF.UI.Controls.DialogBackdropMode.Blur;

        public PF.UI.Controls.DialogBackdropMode Backdrop
        {
            get => _backdrop;
            set => SetProperty(ref _backdrop, value);
        }

        public Prism.Commands.DelegateCommand ShowDialogCommand => new(async () =>
        {
            var card = new System.Windows.Controls.Border
            {
                Width = 360,
                Padding = new Thickness(24, 20, 24, 16),
                CornerRadius = new CornerRadius(12)
            };
            card.SetResourceReference(System.Windows.Controls.Border.BackgroundProperty, "FloatingSurfaceBrush");
            var stack = new System.Windows.Controls.StackPanel();
            var title = new System.Windows.Controls.TextBlock { Text = $"遮罩：{Backdrop}", FontSize = 16, FontWeight = FontWeights.SemiBold };
            title.SetResourceReference(System.Windows.Controls.TextBlock.ForegroundProperty, "PrimaryTextBrush");
            var body = new System.Windows.Controls.TextBlock
            {
                Text = "Blur：打开时把下面的页面按 1/4 分辨率拍一张、模糊一次当背景，对话框打开期间背景是静止的。",
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 10, 0, 16)
            };
            body.SetResourceReference(System.Windows.Controls.TextBlock.ForegroundProperty, "SecondaryTextBrush");
            var ok = new System.Windows.Controls.Button
            {
                Content = "关闭",
                HorizontalAlignment = HorizontalAlignment.Right,
                Command = PF.UI.Controls.DialogOverlay.CloseDialogCommand
            };
            ok.SetResourceReference(FrameworkElement.StyleProperty, "ButtonPrimary");
            stack.Children.Add(title);
            stack.Children.Add(body);
            stack.Children.Add(ok);
            card.Child = stack;
            await PF.UI.Controls.DialogOverlay.Show(card, "MotionDialog");
        });

        private double _progress = 20;

        public double Progress
        {
            get => _progress;
            set => SetProperty(ref _progress, value);
        }

        public Prism.Commands.DelegateCommand StepProgressCommand => new(() => Progress = Progress >= 100 ? 0 : Math.Min(100, Progress + 17));

        public System.Collections.ObjectModel.ObservableCollection<Row> LiveRows { get; } = CreateRows();

        private int _rowNo = 3;

        public Prism.Commands.DelegateCommand AddRowCommand => new(() =>
        {
            _rowNo++;
            var states = new[] { "运行中", "待机", "报警" };
            LiveRows.Insert(0, new Row($"WS{_rowNo % 2 + 1}-{_rowNo:00}", _rowNo % 2 == 0 ? "上料" : "检测", states[_rowNo % 3]));
        });

        public const string XamlBatch4 = @"<!-- 骨架屏：IsLoading 时显示占位，数据到了内容 0.2 秒淡入；预设 SkeletonTableTemplate / SkeletonCardTemplate -->
<pf:SkeletonPanel IsLoading=""{Binding IsBusy}"" PlaceholderTemplate=""{StaticResource SkeletonTableTemplate}"">
    <DataGrid ItemsSource=""{Binding Rows}"" />
</pf:SkeletonPanel>
<pf:Skeleton Shape=""Text"" Lines=""3"" />  <pf:Skeleton Shape=""Circle"" Width=""32"" Height=""32"" />
<!-- 整页大表格在弱显卡上：pf:Skeleton.ShimmerEnabled=""False"" 只留灰块（可继承） -->

<!-- 对话框背景：Default（原来的暗色 / 雾面）/ Frosted / Blur（打开时拍一次快照模糊，拍不到 HwndHost 里的内容） -->
<pf:DialogOverlay Token=""Main"" BackdropMode=""Blur"" BlurRadius=""24"">...</pf:DialogOverlay>

<!-- 默认关闭的两项 -->
<ProgressBar Value=""{Binding Progress}"" pf:ProgressBarAttach.SmoothValue=""True"" />
<DataGrid pf:DataGridAttach.FadeInNewRows=""True"" />   <ListBox pf:ListBoxAttach.FadeInNewItems=""True"" />";

        // ── 第 3 批：指示条 / 数字滚动 / 依次入场 ──

        private bool _indicatorAnimated = true;

        public bool IndicatorAnimated
        {
            get => _indicatorAnimated;
            set => SetProperty(ref _indicatorAnimated, value);
        }

        private double _output = 12840;

        /// <summary>数字滚动演示：产量。</summary>
        public double Output
        {
            get => _output;
            set => SetProperty(ref _output, value);
        }

        private double _yield = 98.6;

        public double Yield
        {
            get => _yield;
            set => SetProperty(ref _yield, value);
        }

        private readonly Random _random = new();

        public Prism.Commands.DelegateCommand RollCommand => new(() =>
        {
            Output += _random.Next(50, 900);
            Yield = Math.Round(95 + _random.NextDouble() * 4.9, 1);
        });

        public const string XamlBatch3 = @"<!-- 选中指示条：默认 TabControl、TabControlInLine 切换标签时 2 px 主色线滑过去（0.25 秒），默认开 -->
<TabControl pf:TabIndicator.IsAnimated=""False"" />   <!-- 关闭：回到每个标签自己画下划线 -->
<!-- 侧边菜单左侧色条、单选按钮组描边同样会滑（ButtonGroupSolid 除外），关闭用同一个附加属性 -->
<pf:SideMenu pf:SlidingIndicator.IsAnimated=""False"" />   <pf:ButtonGroup pf:SlidingIndicator.IsAnimated=""False"" />

<!-- 数字滚动（默认不用）：加在 TextBlock 上，不要再绑定 Text -->
<TextBlock pf:NumberRoll.Value=""{Binding Output}"" pf:NumberRoll.Format=""N0"" pf:NumberRoll.Duration=""0:0:0.4"" />

<!-- 依次入场（默认关）：面板第一次加载时前 12 个子元素每隔 30 毫秒淡入并上移 12 px -->
<WrapPanel pf:EntranceAnimation.IsEnabled=""True"" pf:EntranceAnimation.StaggerMilliseconds=""30""
           pf:EntranceAnimation.Offset=""12"" pf:EntranceAnimation.MaxItems=""12"" />
<!-- 同一个面板只自动播一次；刷新数据后想再播一次：EntranceAnimation.Replay(panel)。
     注意 ContentControl 换内容、模板不变时不会重建面板 -->";

        public const string XamlExpand =@"<!-- 展开折叠：箭头 0.15 秒旋转，内容 0.2 秒淡入并下滑 4 px（Expander / TreeView / PropertyGrid 分组，默认开） -->
<Expander Header=""设备参数"" pf:ExpandAnimation.IsEnabled=""False"" />   <!-- 单个关闭；可继承，设在窗口上整窗关闭 -->

<!-- 切页过渡：TransitionMode 新增 FadeSlideUp（淡入 + 上移 12 px，0.25 秒），Prism 区域可直接用 -->
<pf:TransitioningContentControl TransitionMode=""FadeSlideUp"" prism:RegionManager.RegionName=""MainRegion"" />

<!-- 空状态：DataGrid / ListView / ListBox / TreeView 设 ShowEmpty，无数据时显示 Empty（0.2 秒淡入） -->
<DataGrid ItemsSource=""{Binding Rows}"" pf:Empty.ShowEmpty=""True"" />";

        public const string CsAssist = @"// 全库统一的动画开关（PF.UI.Shared.Tools）
bool on = AnimationAssist.IsEnabled;     // = Windows 动画效果打开 && 不在远程桌面 && !ForceDisabled
AnimationAssist.ForceDisabled = true;    // 程序自己关闭全部动画（例如“低性能模式”），运行中切换立即生效
AnimationAssist.Changed += (_, _) => { /* 开关变化（UI 线程） */ };

// XAML：循环动画的触发器加一个条件
// <Condition Binding=""{Binding IsEnabled, Source={x:Static tools:AnimationAssist.State}}"" Value=""True"" />

// 另一个省资源的办法：启动时（任何动画创建之前）把全程序动画限制在 30 帧（PF.UI.Shared.Tools.Helper）
ConfigHelper.Instance.SetTimelineFrameRate(30);";
    }
}
