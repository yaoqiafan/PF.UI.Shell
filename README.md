# PF.UI

企业级 WPF UI 组件库，同时面向 .NET 8 与 .NET 10（net8.0-windows / net10.0-windows）。提供 90+ 自定义控件、完整深色/浅色主题、7400+ Material Design 图标、思源黑体七字重嵌入字体，以及配套的值转换器、附加属性、交互行为工具集。

## 项目结构

```
PF.UI.slnx
├── PF.UI                   → 演示应用（Prism 9 Bootstrapper + 26 个演示页）
├── PF.UI.Infrastructure    → Prism 基础设施（行为、导航、对话框基类）
├── PF.UI.Controls          → 自定义控件库（NuGet 打包）
├── PF.UI.Resources         → 主题资源字典（NuGet 打包）
└── PF.UI.Shared            → 共享工具（转换器、帮助类、Interop，NuGet 打包）
```

依赖链（严格单向）：

```
PF.UI
  └── PF.UI.Infrastructure
        └── PF.UI.Resources
              └── PF.UI.Controls
                    └── PF.UI.Shared
```

## 技术栈

| 依赖 | 版本 |
|------|------|
| .NET | 8.0 / 10.0（net8.0-windows、net10.0-windows 双目标，由 `PFDotNet` 选择）|
| WPF | 内置 |
| Prism.DryIoc | 9.0.537 |
| DryIoc | 6.x |
| XAMLTools.MSBuild | 1.0.0-alpha（主题合并）|

NuGet 版本统一管理：`Directory.Packages.props`

## 快速开始

### 安装 NuGet 包

```powershell
dotnet add package PF.UI.Controls
dotnet add package PF.UI.Resources
dotnet add package PF.UI.Shared
```

### 引入主题（App.xaml）

```xml
<Application.Resources>
    <ResourceDictionary>
        <ResourceDictionary.MergedDictionaries>
            <!-- 控件模板 + 所有附加属性/转换器预注册 -->
            <ResourceDictionary Source="/PF.UI.Resources;component/Themes/Default.xaml"/>
            <!-- 浅色配色（替换为 Colors/Dark.xaml 启用深色主题）-->
            <ResourceDictionary Source="/PF.UI.Resources;component/Colors/Default.xaml"/>
        </ResourceDictionary.MergedDictionaries>
    </ResourceDictionary>
</Application.Resources>
```

### 使用控件

推荐用统一命名空间，一个 `pf` 前缀即可引用控件、转换器和样式选择器（原 `clr-namespace` 写法照常可用）：

```xml
<Window xmlns:pf="https://powerfocus.com.cn/pf/ui">
    <StackPanel>
        <pf:PackIcon Kind="Heart" Width="32" Height="32"
                     Foreground="{DynamicResource PrimaryBrush}" />
        <pf:Growl.GrowlPanel />
        <pf:Badge Content="99+" Status="Error" />
        <pf:Tag Content="可删除" ShowCloseButton="True" />
        <pf:RangeSlider ValueStart="20" ValueEnd="80" />
    </StackPanel>
</Window>
```

## 运行演示应用

```powershell
cd source\repos\PF.UI
dotnet restore
dotnet run --project PF.UI -f net8.0-windows    # 或 -f net10.0-windows
```

目标框架由 `Directory.Build.props` 里的 `PFDotNet` 决定：`all`（默认，net8 与 net10 都编）、`8`、`10`。
只装了 .NET 8 SDK 的机器用 `dotnet build -p:PFDotNet=8`。

发版前打开演示程序的「回归点检」页逐项点检（net8、net10 和深浅两套主题各走一遍）。

演示应用包含 **26 个页面**，覆盖全部控件、附加属性、转换器和交互行为。

## 控件清单

### 自定义控件（90+）

| 分类 | 控件 |
|------|------|
| **按钮** | `ProgressButton` `SplitButton` `ButtonGroup` `ContextMenuButton` `Shield` |
| **文本输入** | `WatermarkTextBox` `SearchBar` `PasswordBox` `PinBox` |
| **选择器** | `AutoCompleteTextBox` `CheckComboBox` `SearchComboBox` `NumericUpDown` `DateTimePicker` `TimePicker` `ColorPicker` `ImageSelector` |
| **布局面板** | `FlexPanel` `HoneycombPanel` `CirclePanel` `UniformSpacingPanel` `WaterfallPanel` `ClipGrid` `Col` `Row` `ElementGroup` |
| **导航** | `SideMenu` `StepBar` `Drawer` `DrawerContainer` `Pagination` `Ribbon` `SlidingTabContainer` |
| **反馈** | `Badge` `Card` `Growl` `Notification` `Poptip` `Divider` `Empty` `Magnifier` `ConfettiCannon` |
| **对话框** | `DialogOverlay` `DialogFrame` |
| **加载/进度** | `LoadingCircle` `LoadingLine` `CircleProgressBar` `WaveProgressBar` |
| **图标** | `PackIcon`（700+ Material Design 图标）|
| **动画** | `Ripple` `TransitioningContentControl` `AnimationPath` `Sprite` `RunningBlock` `ToggleBlock` |
| **标签** | `Tag` `TagContainer` |
| **评分** | `Rate` `RateItem` |
| **滑块** | `PreviewSlider` `RangeSlider` `CompareSlider` |
| **时间** | `FlipClock` `Clock` `ListClock` `CalendarWithClock` `DateTimeSelector` |
| **属性网格** | `PropertyGrid`（12 种 Editor）|
| **窗口** | `Window` `BlurWindow` `GlowWindow` |
| **截图** | `Screenshot` `ScreenshotWindow` |
| **文本** | `HighlightTextBlock` `OutlineText` `SimpleText` |
| **其他** | `DashedBorder` `BlendEffectBox` `GotoTop` `Watermark` `ChatBubble` |

### 原生控件样式重写（32 个）

Button、ToggleButton、RepeatButton、CheckBox、RadioButton、TextBox、PasswordBox、ComboBox、ListBox、ListView、DataGrid、TreeView、Menu、ContextMenu、ToolBar、StatusBar、TabControl、Expander、GroupBox、Label、TextBlock、Slider、ProgressBar、ScrollViewer、ToolTip、Separator、DatePicker、Calendar、RichTextBox、GridSplitter、Frame

### 附加属性（28 个类）

| 最常用 | 功能 |
|--------|------|
| `InfoElement` / `TitleElement` | 为输入控件附加标题、占位符、必填标记（支持继承）|
| `BorderElement` | `CornerRadius` 继承链、`Circular` 自动正圆 |
| `WindowAttach` | `IsDragElement` 拖窗、`IgnoreAltF4`、`HideWhenClosing` |
| `ScrollViewerAttach` | `AutoHide`、`Orientation` 横向滚轮、`IsDisabled` 防穿透 |
| `IconElement` | 向控件模板注入自定义 Geometry 图标 |
| `RippleAssist` | Ripple 涟漪行为控制 |

### 值转换器（33 个）

`Boolean2BooleanReConverter` · `Boolean2StringConverter` · `Boolean2VisibilityReConverter` · `BooleanArr2BooleanConverter` · `BooleanArr2VisibilityConverter` · `Object2BooleanConverter` · `Object2BooleanReConverter` · `Object2VisibilityConverter` · `Object2VisibilityReConverter` · `Object2StringConverter` · `String2VisibilityConverter` · `String2VisibilityReConverter` · `Int2StringConverter` · `Long2FileSizeConverter` · `Number2PercentageConverter` · `DoubleMinConverter` · `Double2GridLengthConverter` · `DateTimeToStringConverter` · `Color2HexStringConverter` · `Color2ChannelAConverter` · `HsbToColorConverter` · `HsbLinearGradientConverter` 等

引入主题后已全部以 `StaticResource` 预注册，无需重复声明。

### 交互行为

| 类 | 功能 |
|----|------|
| `EventToCommand` | 任意 CLR 事件 → ViewModel 命令（支持 `PassEventArgsToCommand`、`MustToggleIsEnabled`）|
| `RoutedEventTrigger` | 支持冒泡/隧道 RoutedEvent 的触发器 |
| `MouseDragElementBehavior` | 鼠标拖拽任意 FrameworkElement（支持限制在父容器范围）|
| `FluidMoveBehavior` | Panel 子元素位移时平滑动画（独立 X/Y 缓动函数）|
| `ControlCommands` | 30+ 预置 RoutedCommand + 5 个全局 ICommand（CloseWindow / ShutdownApp / OpenLink 等）|

> **该用哪套 `Interaction.Triggers`**：本库自带一套 Interactivity（`pf:Interaction`，库内样式在用，不依赖 Prism）。
> 用 Prism 的程序还会通过 Prism.Wpf 间接引用 Microsoft.Xaml.Behaviors.Wpf（`http://schemas.microsoft.com/xaml/behaviors`）。
> 两套互相独立、互不识别，同一个元素上建议只用其中一套，避免维护时混淆。配合本库控件使用时优先用 `pf:` 这套。

## 主题系统

```
PF.UI.Resources/
├── Themes/
│   ├── Basic/
│   │   ├── 01_Brushes.xaml
│   │   ├── 02_Converters.xaml     ← 转换器预注册
│   │   ├── 03_Effects.xaml
│   │   ├── 04_Fonts.xaml          ← 思源黑体 SC 7字重
│   │   ├── 05_Geometries.xaml
│   │   ├── 09_Sizes.xaml
│   │   ├── 10_Behaviors.xaml
│   │   └── 11_ControlBaseStyle.xaml
│   └── Default.xaml               ← XAMLTools 构建时自动合并所有 Themes/**/*.xaml
└── Colors/
    ├── Color/ColorDefault.xaml    ← 浅色颜色值（改颜色改这里）
    ├── Color/ColorDark.xaml       ← 深色颜色值
    ├── Default.xaml               ← 浅色色板：颜色 + 全部与主题相关的画刷（脚本生成）
    └── Dark.xaml                  ← 深色色板
```

> **注意**：不要直接编辑 `Themes/Default.xaml`，该文件由 `XAMLTools.MSBuild` 在构建时自动生成。请编辑 `Themes/` 子目录下的各分类文件。
> 色板里的画刷（`Colors/Default.xaml`、`Colors/Dark.xaml`）也不要手改：改了 `Colors/Color/` 下的颜色后，在仓库根目录运行
> `python3 tools/generate-palette.py` 重新生成，两份色板的画刷键一一对应。

### 切换深浅主题

```csharp
using PF.UI.Shared.Data;
using PF.UI.Shared.Tools;

ThemeManager.ApplyTheme(ThemeMode.Dark);    // 深色
ThemeManager.ApplyTheme(ThemeMode.Light);   // 浅色
ThemeManager.ApplyTheme(ThemeMode.System);  // 跟随 Windows 的深浅设置，系统切换时自动跟着变
```

`ApplyTheme` 只替换色板字典，不重载 `Themes/Default.xaml`，切换是即时的。上面 App.xaml 的两层写法不用改：
它会找到已合并的色板并原地替换。原先“替换色板 + 重新加载 Themes/Default.xaml”的写法仍然可用，只是慢。

切换时播放涟漪扩散（新主题从点击的按钮处以圆形扩散到整个窗口，含标题栏）：

```csharp
using PF.UI.Controls;

ThemeTransition.Apply(ThemeMode.Dark, themeButton);             // 换主题 + 扩散
ThemeTransition.Run(themeButton, () => { /* 换主题、换图标… */ });  // 切换时还要一起改别的内容
```

第三个参数是时长，默认 500 ms。关闭动画（AnimationAssist）时直接切换；只对按钮所在的窗口播放。

色板从 1.4 / 2.4 起新增这些键（原有键含义不变）：

- `Surface0Brush`～`Surface3Brush`：表面色阶（画布 → 卡片 → 分区 / 表头 / 悬停）
- `OnPrimaryBrush`、`OnSuccessBrush`、`OnInfoBrush`、`OnWarningBrush`、`OnDangerBrush`：彩色填充上的前景色
- `PrimarySolidBrush`、`SuccessSolidBrush`、`InfoSolidBrush`、`WarningSolidBrush`、`DangerSolidBrush`：纯色填充
- `FocusBrush`：键盘焦点描边

### Win11 窗口

`pf:Window` 在 Win11 上默认使用系统圆角，深色标题栏跟随主题（影响 DWM 描边和 Alt+空格 系统菜单）。可调属性：
`CornerPreference`（设为 `DoNotRound` 改回直角）、`UseDarkTitleBar`（null 跟随主题，true / false 固定）、
`BackdropType`（Mica 等材质，默认 None，需 Win11 22H2）、`IsSnapLayoutEnabled`（悬停最大化按钮弹出贴靠布局，默认关闭）。
Win10 及更早系统上这些属性自动无效。

## Prism 对话框集成

PF.UI 提供两种对话框模式：

```csharp
// 模式 1：DialogOverlay 页内遮罩（同页面视觉树，await 等待结果）
var frame = new DialogFrame { Header = "确认", Content = ... };
var result = await DialogOverlay.Show(frame, "MyToken");

// 模式 2：Prism IDialogService 独立窗口（继承 pf:Window）
// App.xaml.cs 注册：
containerRegistry.RegisterDialogWindow<PFDialogWindow>();
containerRegistry.RegisterDialog<MyDialogView, MyDialogViewModel>("MyDialog");

// ViewModel 注入使用：
_dialogService.ShowDialog("MyDialog", parameters, result => { ... });
```

## NuGet 打包

`Release` 构建自动生成 NuGet 包（三个可打包项目）：

```powershell
dotnet build -c Release
# 输出：
# PF.UI.Controls/bin/Release/*.nupkg
# PF.UI.Resources/bin/Release/*.nupkg
# PF.UI.Shared/bin/Release/*.nupkg
```

默认 `PFDotNet=all`，每个 nupkg 同时带 `lib\net8.0-windows` 与 `lib\net10.0-windows`。
PF.UI.Controls、PF.UI.Resources、PF.UI.Shared 的模板与代码强绑定：3.0 起三包用同一个版本号（`Directory.Build.props` 的 `PFUIVersion`），
包之间是精确依赖，只升级其中一个包时 NuGet 会直接报错。

### 从 2.x 升级到 3.0

3.0 删除了下游没有使用的控件与资源，升级前请在项目里搜一遍下面这些名字：

- 控件：`pf:Chip`（改用 `pf:Tag`）、`PopupWindow`（改用 Prism 对话框或 `pf:Window`）、`pf:NotifyIcon`（改用 WinForms NotifyIcon）
- 转换器：`NullableToVisibilityConverter`、`NullableToVisibilityReConverter`、`BrushRoundConverter`
- 资源键：`06_DrawingImages.xaml` 的全部键、`05_Geometries.xaml` 中 44 个图标几何（`ConfigGeometry` 保留）、`PathBaseStyle` 等 17 个路径样式
- 类型：`PF.UI.Shared.Data.MaterialColors`（已移到演示程序）；`FullScreenHelper` 改在 `PF.UI.Shared.Tools.Helper`；
  `GlowEdge` 等 5 个 GlowWindow 内部类型改在 `PF.UI.Controls`
- 移植残留（已删）：`MessageBoxInfo`、`OperationResult`、`ResultType`、`ColorRange`、`HatchBrushGenerator`、`HatchStyle`、
  `ImageCodecInfo`、`ImageCodecFlags`、`ComparerGenerator`、`DateTimeRangeComparer`、`IconHelper`、`SecurityHelper`、
  `InputClickHelper`、`SplashScreenHelper`、`GlobalShortcut`、`KeyboardHook`、`ClipboardHook`、`SystemMenuHook`、
  `ISingleOpen`、`SingleOpenHelper`、`SpeTextBlock`，以及 `InteropMethods` / `InteropValues` 里托盘、跨进程读内存和 GDI+ 相关的成员
- 附加属性（已删）：`EdgeElement.TopContent` / `RightContent` / `BottomContent`、`IconElement.Image`、`InfoElement.MaxContentHeight`
- 图片：`PF.UI.Resources` 包里的 `Images/PNG/1.png`～`11.png`、`DevOps-*.png`

`DateTimeSelector` 默认换了新外观（结构不变，开始、结束两栏，高度约多 20 px），升级前在下游搜：

- `DateTimeSelectorBaseStyle` / `DateTimeSelectorCardStyle` / `DateTimeSelectorCardHorizontalStyle`：外观换新；
  要和 2.x 完全一样，改用 `DateTimeSelectorLegacyStyle` / `DateTimeSelectorLegacyCardStyle` / `DateTimeSelectorLegacyCardHorizontalStyle`
- 默认样式不再有 `Margin="8,0"`（2.x 模板里又用了一次，实际左右各空 16 px），需要时在页面上自己设
- 自定义的 `ControlTemplate TargetType="pf:DateTimeSelector"`：旧的 `PART_` 名都保留，照常工作，但没有键入和校验
- `CheckBoxHeight`：只对 Legacy 样式有效
- 没绑定 `StartTime` / `EndTime`、依赖“默认等于程序启动时刻”的代码：现在默认是控件创建时的当天整天
- `TimeRangeChanged`：点快捷区间时只收到一次（2.x 是两次）

3.0 的配色有几处键名不变、外观会变：`PrimaryBrush` 等 5 个状态画刷和 `TitleBrush` 由渐变改为纯色；
悬停边框改用新键 `BorderStrongBrush`；状态色当文字用时改用新键 `AccentTextBrush` / `DangerTextBrush` 等（对比度够 4.5:1）。

启动屏 `Splash` 原有接口不变，外观有两处会变：默认 `WindowMode = Auto`，按系统版本选：Win10 一律用仿 Mica（`Wallpaper`，读桌面壁纸自己画，不依赖系统模糊），
Win11 22H2 起能用时改为半透明磨砂（系统窗口，尺寸 788×448），不能用时也用仿 Mica；
要固定样式可设 `WindowMode = SplashWindowMode.MaterialCard / SystemSolid`；`MessageType` 默认值由 `Success` 改为 `Info`，初始状态文字不再是绿色。

启动屏默认带五项动效，各有开关（`ShowDialog` 前设置）：`EnableEntranceAnimation` 入场、`EnableLogoShine` LOGO 扫光、
`EnableAmbientGlow` 背景流光、`EnableStatusTransition` 状态文字与进度过渡、`EnableExitAnimation` 退场。
Windows 关闭“动画效果”时全部不播放。退场会让 `ShowDialog` 晚约 0.3 秒返回；加载代码同步占住 UI 线程时动画会停住，不影响加载结果。

### 半透明窗口

`pf:Window` 设 `BackdropType="Acrylic"`（或 `Mica`）即为半透明，`MaterialOpacity`（0～1，默认 0.3）是叠在材质上的主题背景色浓度：

- Win11 22H2 起用系统材质，带系统圆角和阴影；Win10 1809 起用系统模糊（方角），Mica 在 Win10 上也换成模糊
- 远程桌面、Windows 关闭透明效果、软件渲染时自动回到实底；`WindowMaterial.IsTranslucencyAvailable` 可查询当前能否用
- 页面里的实底控件会挡住材质。常用做法是材质生效时在窗口资源里把 `BackgroundBrush` 换成透明，页面底色透出材质，
  卡片、输入框等用 `RegionBrush` 的控件保持实底（演示程序“窗口 > 主窗口半透明”就是这样做的）
- 盖在页面上的抽屉、浮层保持实底，否则下面的页面会透出来和它叠在一起
- 材质可能在运行中被系统收回或恢复（关闭透明效果、远程桌面）。改透明背景要跟着 `IsMaterialActive` 变化
  （如 `DependencyPropertyDescriptor.AddValueChanged`），材质没了就恢复实底：窗口底层是透明的，留着透明背景会显示成黑色
- Win11 上材质生效时窗口不画自己的 1px 描边，边框和阴影由系统画；Win10 系统模糊是方角，保留描边
- 材质生效时去掉窗口的 `WS_SYSMENU`，否则系统会在透明标题栏下面再画一组最小化 / 最大化 / 关闭按钮（看起来像重影）。
  自绘按钮、Alt+F4、点标题栏图标弹出的系统菜单不受影响，Alt+空格不再弹出系统菜单
- 半透明是系统合成器画的，程序只负责打开。有些电脑上系统本身不出模糊（任务栏、开始菜单也是实色），
  常见于装了远程控制软件的虚拟显示器、显卡驱动异常等，这时窗口看到的是系统给的实色底，程序侧无法判断

### 动画开关（AnimationAssist）

库里的动画统一读 `AnimationAssist.IsEnabled`（`PF.UI.Shared.Tools`）= Windows「动画效果」打开 且 不在远程桌面 且 程序没有设 `AnimationAssist.ForceDisabled`。
关闭时切页、对话框、通知、焦点效果、启动屏等一次性动画直接显示终点，不确定进度条、波浪进度、Badge 扩散、加载圈、跑马灯、路径动画等循环动画停住；
悬停变色这类短过渡不受影响。运行中切换立即生效。工控机想再省一点，可在启动时（任何动画创建之前）调用
`ConfigHelper.Instance.SetTimelineFrameRate(30)` 把全程序动画限制在 30 帧。
自定义模板里的循环动画想跟随开关：触发器改成 `MultiDataTrigger`，加条件
`<Condition Binding="{Binding IsEnabled, Source={x:Static tools:AnimationAssist.State}}" Value="True" />`
（`xmlns:tools="clr-namespace:PF.UI.Shared.Tools;assembly=PF.UI.Shared"`）。

### 展开折叠、切页、空状态

- Expander、TreeView、PropertyGrid 分组展开时箭头旋转、内容淡入滑入（0.2 秒），默认开；`pf:ExpandAnimation.IsEnabled="False"` 关闭，可继承，设在窗口上整窗关闭。
- 切页：`<pf:TransitioningContentControl TransitionMode="FadeSlideUp" prism:RegionManager.RegionName="MainRegion" />`
  可以直接作为 Prism 区域使用，切换时淡入并上移 12 px。
- 空状态：DataGrid、ListView、ListBox、TreeView 设 `pf:Empty.ShowEmpty="True"`，没有数据时在列表区域中间显示 Empty（淡入）。

### 选中指示、数字滚动、依次入场

- 选中项变化时指示滑到新位置，默认开：默认 TabControl、`TabControlInLine` 的选中线；侧边菜单（默认样式与 `SideMenuAccordion`）左侧色条，跨分组也滑；
  单选按钮组的选中描边，首尾圆角一起过渡（填充型 `ButtonGroupSolid` 不滑，选中照旧整块切换）。
  `pf:SlidingIndicator.IsAnimated="False"`（设在 TabControl / SideMenu / ButtonGroup 上，可继承）关闭，回到每项自己画；`pf:TabIndicator.IsAnimated` 是同一个属性。
- 数字滚动（默认不用）：`<TextBlock pf:NumberRoll.Value="{Binding Output}" pf:NumberRoll.Format="N0" />`，不要再绑定 `Text`；刷新比时长（默认 0.4 秒）快时显示会略落后。
- 依次入场（默认关）：Panel 上加 `pf:EntranceAnimation.IsEnabled="True"`，第一次加载时前 12 个子元素依次淡入上移；Prism 页面每次导航都重建时每次都会播，想手动再播一次用 `EntranceAnimation.Replay(panel)`。

### 骨架屏、对话框背景模糊、进度平滑、新增行淡入

- 骨架屏：`<pf:SkeletonPanel IsLoading="{Binding IsBusy}" PlaceholderTemplate="{StaticResource SkeletonTableTemplate}">真实内容</pf:SkeletonPanel>`；
  预设还有 `SkeletonCardTemplate`，也可以自己用 `pf:Skeleton`（Shape = Text / Rect / Circle）拼。整页大表格在弱显卡上可设 `pf:Skeleton.ShimmerEnabled="False"` 只留灰块。
- 对话框背景：`<pf:DialogOverlay BackdropMode="Blur">`，打开时把下面页面拍一张模糊一次（静止）；默认 `Default` 与原来一样。拍不到 WinForms 控件、相机画面等 HwndHost 内容。
- 默认关闭的两项：`pf:ProgressBarAttach.SmoothValue="True"`（进度平滑）；`pf:DataGridAttach.FadeInNewRows="True"`、`pf:ListBoxAttach.FadeInNewItems="True"`（新增项淡入，日志类频繁插入的表格不要开）。

### 按需加载（DeferredContent）

控件很多的页面一次性构建时，XAML 解析、套模板、排版都在 UI 线程上，这段时间界面不响应、动画全部停住（切页时最明显）。
把页面按章节放进 `DeferredContent`，页面先只建框架，其余内容在空闲时分批构建，每批之间界面照常响应：

```xml
<Border x:Name="Section_报表">          <!-- 后台代码要引用的元素放在模板外 -->
    <pf:DeferredContent>               <!-- Mode="WhenVisible"：滚到附近才建 -->
        <DataTemplate>
            <StackPanel> …这一节的内容… </StackPanel>
        </DataTemplate>
    </pf:DeferredContent>
</Border>
```

第一屏的内容不要放进去（否则页面刚打开时是空的）。模板里的 `x:Name` 不生成后台字段；DataContext 继承自外面。
构建前占 `PlaceholderHeight`（默认 200）高度；要在跳转前确保建好可调 `LoadNow()`。
### 输入控件焦点效果

文本框、密码框、下拉框、数字框、日期 / 时间选择器、搜索框等获得焦点或打开下拉时显示同一种效果，用 `pf:FocusEffect.Mode` 选择：
`Underline`（默认，底部主色线从中间展开）、`Border`（整圈主色边框从中心放大，2.x 的效果）、`None`（不显示）。
它是可继承的附加属性，设在窗口上即整个窗口生效，例如在 App.xaml 的窗口样式里加
`<Setter Property="pf:FocusEffect.Mode" Value="Border" />`；也可以单独设在某个控件或容器上。
`pf:BorderElement.IsFocusAnimationEnabled="False"` 时不播放动画，直接显示整圈主色边框。
自定义输入控件模板想用同样的效果：在获得焦点的触发器里设 `pf:FocusEffect.IsActive="True"`，并把输入框边框命名为 `border`。

### 仿 Mica（Win10 可用）

`WallpaperBackdrop.Attach(window, tintOpacity)` 给任意窗口套上仿 Mica 背景：不用系统模糊，读桌面壁纸缩小、模糊一次，
按窗口在屏幕上的位置取对应一块做背景，再叠主题色（`TintOpacity`，建议 0.6 以上）。Win10 / Win11、远程桌面、软件渲染下都一样，
不会因为系统模糊失效而发黑；拖动、缩放时只改取图范围，开销只有套用时处理一次小图。和系统 Mica 的区别：失去焦点后不变实色；
壁纸是纯色或没有壁纸时就是一层主题色。演示程序“窗口 > 仿 Mica”和启动屏第 5 节 `Wallpaper` 模式可以看效果。

### 时间区间选择（DateTimeSelector 3.0）

同一个控件用 `Mode` 换外观，起止时间、快捷区间、班次、校验逻辑只有一份：

- `Split`（默认）：开始、结束两栏，每栏可直接逐段键入，右侧日历按钮打开单月日历和时分秒列表；快捷区间是一排胶囊。
  三个样式键：竖排 `DateTimeSelectorBaseStyle`（默认）、卡片 `DateTimeSelectorCardStyle`、横排卡片 `DateTimeSelectorCardHorizontalStyle`；
  2.x 原样的外观留作 `DateTimeSelectorLegacyStyle` 等三个 Legacy 样式
- `Range`：一体化区间框，框里直接逐段键入；弹层里有快捷列表、双月区间日历（可跨月）、时分秒，点“确定”才生效
- `Compact`：32 px 胶囊，适合筛选工具栏；弹层里点快捷按钮立即生效
- `Shift`：按日期和班次选，7 天日期条 + 班次按钮 + 时间轴（两端拖动，5 分钟一档，松手生效），没有弹层
- `Touch`：给没有键盘的面板机，两个 52 px 大字段，弹层里是年月日时分滚轮，“下一步 / 确定”；
  Split 模式设 `UseWheelPopup="True"` 也能把弹层换成滚轮

常用属性：`ShowSeconds`（不显示秒时开始取 :00、结束取 :59）、`MaxSpan`（最长区间，超过时提示且不生效，默认不限）、
`MinDate` / `MaxDate`、`HasError` / `ErrorText`、`ActivePreset`（当前快捷区间，手动改时间后为 null）。
快捷区间点了就记下具体起止，不会随时间自动变；查询前可调用 `RefreshPreset()` 按当前时间重算。
班次在程序启动时配一次：`DateTimeSelector.DefaultShifts.Add(new ShiftDefinition("N", "夜班", TimeSpan.FromHours(20), TimeSpan.FromHours(8)))`，
跨午夜的夜班算在开始那天。

两处行为变化：起止默认值改为控件创建时的当天整天（原来是程序启动那一刻）；点“近一周 / 近一月”时 `TimeRangeChanged`
只触发一次（原来两次）。

### 弹出层材质

`PopupMaterial.IsEnabled = true` 全局开启（默认关闭），右键菜单、ToolTip、下拉框、子菜单用系统模糊加半透明底（方角，去掉自绘阴影），
Growl 用半透明底加细高光描边，对话框遮罩变成浅色雾面。单个控件或一片区域可设 `pf:PopupMaterial.UseMaterial="True/False"` 覆盖。
不满足半透明条件（同上）时保持实底。演示程序“窗口 > 窗口材质”页有新旧对比。

## 演示页面列表

3.0 起演示程序按“每个控件一页”组织：原来按分组放在一起的大页面拆成了一个控件（或一组相关的小控件）一页，原“样式变体”总览页取消，各样式变体放到对应控件页最下面的“样式变体”小节，滚到附近才加载。新页面用 `controls:DemoPage` 外壳（页头加可滚动正文）；同一组的几个页面共用原来那一页的 ViewModel（见 `App.xaml.cs` 的 `ConfigureViewModelLocator`）；`App.xaml.cs` 自动注册 `PF.UI.Views.Demos` 命名空间里以 View 结尾的 UserControl，加页不用再手动注册。

| 分组 | 页面 | 覆盖控件 |
|------|------|---------|
| 概览 | OverviewDemoView | 快速开始、项目架构、控件统计 |
| 按钮 | ButtonDemoView | Button 全样式、ButtonIcon、ContextMenuButton、Shield |
| 按钮 | ToggleButtonDemoView | ToggleButton、Switch、Flip、Loading、ContextMenuToggleButton |
| 按钮 | RadioButtonDemoView | RadioButton、ButtonGroup |
| 按钮 | RepeatButtonDemoView | RepeatButton |
| 按钮 | ProgressButtonDemoView | ProgressButton |
| 按钮 | SplitButtonDemoView | SplitButton |
| 输入 | TextBoxDemoView | TextBox、TextBoxExtend、TextBoxPlus、多行 |
| 输入 | PasswordBoxDemoView | PasswordBox、PinBox |
| 输入 | SearchBarDemoView | SearchBar |
| 输入 | NumericUpDownDemoView | NumericUpDown |
| 输入 | ComboBoxDemoView | ComboBox、ComboBoxCapsule、EnumDataProvider |
| 输入 | CheckComboBoxDemoView | CheckComboBox |
| 输入 | SearchComboBoxDemoView | SearchComboBox、AutoCompleteTextBox |
| 输入 | ImageSelectorDemoView | ImageSelector |
| 输入 | ValidationDemoView | RegexRule、NoBlankTextRule、RegexJudgment |
| 数据 | DataGridDemoView | DataGrid、DataGrid.Small、三态排序 |
| 数据 | ListDemoView | ListBox、ListView、排列方式 |
| 数据 | TreeViewDemoView | TreeView |
| 数据 | PropertyGridDemoView | PropertyGrid、DatePropertyEditor、TimePropertyEditor |
| 数据 | PaginationDemoView | Pagination |
| 数据 | MediaDemoView | CoverView、CoverFlow、图片画廊 |
| 布局 | FlexPanelDemoView | FlexPanel |
| 布局 | SpacingPanelDemoView | UniformSpacingPanel、SimpleStackPanel、Col/Row、ClipGrid |
| 布局 | WaterfallPanelDemoView | WaterfallPanel、RelativePanel |
| 布局 | ShapePanelDemoView | CirclePanel、HoneycombPanel、AxleCanvas |
| 布局 | ContainerDemoView | GroupBox、Expander、ElementGroup |
| 导航 | SideMenuDemoView | SideMenu、SideMenuAccordion |
| 导航 | TabControlDemoView | TabControl、pf:TabControl |
| 导航 | RibbonDemoView | Ribbon、Menu、ContextMenu |
| 导航 | StepBarDemoView | StepBar |
| 导航 | DrawerDemoView | Drawer |
| 反馈 | GrowlDemoView | Growl |
| 反馈 | NotificationDemoView | Notification、Poptip |
| 反馈 | StatusMarkDemoView | Badge、StatusCapsule、BorderTip、Label |
| 反馈 | CardDividerDemoView | Card、Divider、Empty |
| 反馈 | LoadingDemoView | LoadingCircle、LoadingLine、ConfettiCannon |
| 反馈 | ProgressBarDemoView | ProgressBar、CircleProgressBar、WaveProgressBar |
| 动画 | AnimationDemoView | Ripple、TransitioningContentControl、AnimationPath、Sprite、RunningBlock |
| 对话框 | DialogDemoView | DialogOverlay（6种）+ Prism IDialogService |
| 图标 | PackIconDemoView | PackIcon 700+ 图标搜索 |
| 涟漪 | RippleDemoView | RippleAssist 全属性 |
| 颜色 | ColorPickerDemoView | ColorPicker |
| 颜色 | ColorManipulationDemoView | 颜色操作工具 |
| 颜色 | ColorPaletteDemoView | Material Design 19×14 调色板 |
| 颜色与文字 | TypographyDemoView | TextBlock 各级字号、颜色和用途样式 |
| 标签评分 | TagDemoView | Tag、TagContainer |
| 标签评分 | RateDemoView | Rate |
| 滑块 | SliderDemoView | Slider、PreviewSlider、CompareSlider |
| 滑块 | RangeSliderDemoView | RangeSlider |
| 时间 | DateTimeSelectorDemoView | DateTimeSelector 五种模式、卡片样式、Legacy |
| 时间 | DateTimePickerDemoView | DatePicker、DateTimePicker、TimePicker |
| 时间 | ClockDemoView | FlipClock、Clock、ListClock、CalendarWithClock、CalendarWithListClock |
| 附加属性 | AttachedDemoView | InfoElement/TitleElement、IconElement、BorderElement、WindowAttach、ScrollViewerAttach |
| 转换器 | ConvertersDemoView | 全部 33 个转换器说明与用法 |
| 交互 | InteractivityDemoView | EventToCommand、ControlCommands、MouseDragElementBehavior、FluidMoveBehavior |
| 窗口 | WindowDemoView | pf:Window、Screenshot、Sprite |
| 窗口 | WindowMaterialDemoView | BlurWindow、GlowWindow、弹出层材质 |
| 杂项 | WatermarkDemoView | Watermark、DashedBorder、辅助样式 |
| 杂项 | BlendEffectDemoView | BlendEffectBox、Magnifier |
| 杂项 | GotoTopDemoView | GotoTop、ChatBubble |
