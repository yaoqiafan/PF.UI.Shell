using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;
using Prism.Commands;
using Prism.Mvvm;
using PF.UI.Controls;
using PF.UI.Shared.Data;

namespace PF.UI.ViewModels.Demos
{
    public class GrowlNotificationViewModel : DemoViewModelBase
    {
        public ObservableCollection<DemoTocItem> TocItems { get; } = new()
        {
            new DemoTocItem { Anchor = "Growl",         Title = "Growl",         Sub = "消息弹窗 / Success / Info / Warning / Danger / Ask" },
            new DemoTocItem { Anchor = "Notification",  Title = "Notification",  Sub = "系统通知" },
            new DemoTocItem { Anchor = "Poptip",        Title = "Poptip",        Sub = "Hover 气泡提示" },
        };

        private string _lastResult = "点击按钮触发反馈...";
        public string LastResult
        {
            get => _lastResult;
            set => SetProperty(ref _lastResult, value);
        }

        public ICommand GrowlSuccessCommand { get; }
        public ICommand GrowlInfoCommand { get; }
        public ICommand GrowlWarningCommand { get; }
        public ICommand GrowlDangerCommand { get; }
        public ICommand GrowlAskCommand { get; }
        public ICommand ShowNotificationCommand { get; }

        private int _notificationCount;

        public const string GrowlToken = "demo-growl";

        public GrowlNotificationViewModel()
        {
            GrowlSuccessCommand = new DelegateCommand(() =>
            {
                Growl.Success("操作成功完成！", GrowlToken);
                LastResult = $"Growl: Success  ({System.DateTime.Now:HH:mm:ss})";
            });
            GrowlInfoCommand = new DelegateCommand(() =>
            {
                Growl.Info("这是一条信息提示。", GrowlToken);
                LastResult = $"Growl: Info  ({System.DateTime.Now:HH:mm:ss})";
            });
            GrowlWarningCommand = new DelegateCommand(() =>
            {
                Growl.Warning("请注意，这可能是一个问题。", GrowlToken);
                LastResult = $"Growl: Warning  ({System.DateTime.Now:HH:mm:ss})";
            });
            GrowlDangerCommand = new DelegateCommand(() =>
            {
                Growl.Error("发生了一个错误！", GrowlToken);
                LastResult = $"Growl: Error  ({System.DateTime.Now:HH:mm:ss})";
            });
            GrowlAskCommand = new DelegateCommand(() =>
            {
                Growl.Ask("确认要删除这条记录吗？", _ => true, GrowlToken);
                LastResult = $"Growl: Ask  ({System.DateTime.Now:HH:mm:ss})";
            });
            ShowNotificationCommand = new DelegateCommand(() =>
            {
                // 颜色用主题资源（SetResourceReference），深浅主题切换时跟着变
                var title = new System.Windows.Controls.TextBlock
                {
                    Text = "PF.UI 演示通知",
                    FontSize = 13,
                    FontWeight = System.Windows.FontWeights.Bold,
                    Margin = new System.Windows.Thickness(0, 0, 0, 4),
                };
                title.SetResourceReference(System.Windows.Controls.TextBlock.ForegroundProperty, "PrimaryTextBrush");
                var body = new System.Windows.Controls.TextBlock
                {
                    Text = $"这是第 {++_notificationCount} 条系统通知，右下角滑入，6 秒后自动关闭（鼠标停在上面时不关）。连续点会依次往上叠，下面的关掉后上面的回落。",
                    FontSize = 11,
                    TextWrapping = System.Windows.TextWrapping.Wrap,
                };
                body.SetResourceReference(System.Windows.Controls.TextBlock.ForegroundProperty, "SecondaryTextBrush");
                var content = new System.Windows.Controls.Border
                {
                    CornerRadius = new System.Windows.CornerRadius(10),
                    BorderThickness = new System.Windows.Thickness(1),
                    Padding = new System.Windows.Thickness(16, 12, 16, 12),
                    Width = 280,
                    Child = new System.Windows.Controls.StackPanel { Children = { title, body } }
                };
                content.SetResourceReference(System.Windows.Controls.Border.BackgroundProperty, "RegionBrush");
                content.SetResourceReference(System.Windows.Controls.Border.BorderBrushProperty, "BorderBrush");
                content.SetResourceReference(System.Windows.UIElement.EffectProperty, "EffectShadow2");
                Notification.Show(content, ShowAnimation.HorizontalMove, false);
                LastResult = $"Notification: 已发送  ({System.DateTime.Now:HH:mm:ss})";
            });
        }

        public const string XamlGrowl = @"<!-- Growl — 消息弹窗（静态方法，代码触发） -->
<!-- 需在 Window 或容器上附加 GrowlParent 属性 -->
<!-- <pf:Window pf:Growl.GrowlParent=""True""> -->

<!-- C# 调用方式 -->
<Button Content=""成功提示""
        Command=""{Binding GrowlSuccessCommand}"" />

<Button Content=""信息提示""
        Command=""{Binding GrowlInfoCommand}"" />

<Button Content=""警告提示""
        Command=""{Binding GrowlWarningCommand}"" />

<Button Content=""错误提示""
        Command=""{Binding GrowlDangerCommand}"" />

<Button Content=""确认弹窗""
        Command=""{Binding GrowlAskCommand}"" />

<!-- Growl 方法：Success / Info / Warning / Error / Fatal / Ask -->";

        public const string XamlNotification = @"// Notification — 屏幕右下角的系统通知（独立置顶窗口，不抢焦点），只能在代码里弹出
// content：任意内容（一般是自己拼的卡片，颜色用 SetResourceReference 跟随主题）
// animation：None / HorizontalMove（右侧滑入）/ VerticalMove（下方滑入）/ Fade（淡入）
// staysOpen：false = 6 秒后自动关闭（鼠标停在上面时不关）；true = 一直开着，自己调 Close()
var card = new Border { Width = 280, Padding = new Thickness(16, 12, 16, 12), CornerRadius = new CornerRadius(10),
                        Child = new TextBlock { Text = ""设备已完成初始化"" } };
card.SetResourceReference(Border.BackgroundProperty, ""RegionBrush"");

var notification = Notification.Show(card, ShowAnimation.HorizontalMove, staysOpen: false);
// notification.Close();   // 需要时提前关闭（带退场动画）";

        public const string XamlPoptip = @"<!-- Poptip — HitMode 触发方式 -->
<Button pf:Poptip.HitMode=""Hover"" pf:Poptip.Content=""悬停触发"" />
<Button pf:Poptip.HitMode=""Click"" pf:Poptip.Content=""点击触发"" />
<Button pf:Poptip.HitMode=""Focus"" pf:Poptip.Content=""聚焦触发"" />
<!-- 手动控制（IsOpen 双向绑定）-->
<ToggleButton x:Name=""T""
              pf:Poptip.HitMode=""None""
              pf:Poptip.IsOpen=""{Binding IsChecked, ElementName=T}""
              pf:Poptip.Content=""手动控制"" />

<!-- PlacementType — 12 个方向 -->
<Button pf:Poptip.Placement=""Top"" pf:Poptip.Content=""上方"" />
<Button pf:Poptip.Placement=""BottomLeft"" pf:Poptip.Content=""左下"" />
<Button pf:Poptip.Placement=""RightTop"" pf:Poptip.Content=""右上"" />
<!-- 可选值：TopLeft/Top/TopRight/LeftTop/Left/LeftBottom
            RightTop/Right/RightBottom/BottomLeft/Bottom/BottomRight -->

<!-- Content 为 UIElement -->
<Button pf:Poptip.HitMode=""Hover"" pf:Poptip.Placement=""Top"">
    <pf:Poptip.Content>
        <StackPanel Orientation=""Horizontal"">
            <pf:PackIcon Kind=""CheckCircle"" Foreground=""{DynamicResource SuccessBrush}"" />
            <TextBlock Text=""UIElement 内容"" />
        </StackPanel>
    </pf:Poptip.Content>
</Button>

<!-- 偏移 -->
<Button pf:Poptip.HorizontalOffset=""40"" pf:Poptip.Content=""右偏 40px"" />";
    }
}
