<div align="center">

<img src="docs/images/banner.jpg" alt="PF.UI 3.0 Enterprise WPF Component Library" width="100%" />

<br />

# PF.UI

**面向现代桌面与工业上位机的企业级 WPF UI 组件库**

[![Version](https://img.shields.io/badge/version-3.4.0-02AD8B?style=flat-square)](./Directory.Build.props)
[![.NET](https://img.shields.io/badge/.NET-8.0%20%7C%2010.0-512BD4?style=flat-square)](./Common.Desktop.props)
[![Platform](https://img.shields.io/badge/platform-WPF%20%7C%20Windows-0078D4?style=flat-square)](#运行演示应用)
[![Dependencies](https://img.shields.io/badge/runtime%20deps-0%20third--party-10893E?style=flat-square)](#架构与分包体系)
[![License](https://img.shields.io/badge/license-MIT-3D3D3D?style=flat-square)](./LICENSE)

<p>
  <a href="#3-分钟快速上手">快速上手</a> ·
  <a href="#核心亮点">核心亮点</a> ·
  <a href="#架构与分包体系">架构与分包</a> ·
  <a href="#主题字体与多语言">主题与多语言</a> ·
  <a href="#特色能力速览">特色能力</a> ·
  <a href="#完整控件与资源清单">控件清单</a> ·
  <a href="#从-2x-升级到-30">升级指南</a>
</p>

</div>

---

**PF.UI** 是由 **聚力智能（PowerFocus）** 维护的企业级 WPF 组件库，同时提供 `net8.0-windows` 与 `net10.0-windows` 双目标程序集。核心库包含 **90+ 自定义控件**、**32 个原生控件样式重写**、**28+ 附加属性类**、**33 个值转换器**与 **7400+ Material Design 图标**，原生内置浅色/深色冻结色板、运行时多语言热切换、Win11/Win10 半透明材质以及面向产线与工控机的大图查看、班次/触控时间区间选择和性能降级机制。

<p align="center">
  <img src="docs/images/preview-overview.png" alt="PF.UI 演示程序深浅主题对比" width="100%" />
</p>

---

## 核心亮点

| 能力维度 | 关键特性 |
| :--- | :--- |
| **工控与桌面双场景打磨** | `DateTimeSelector 3.0`（支持分栏 / 区间 / 紧凑 / 班次 / 触控滚轮 5 种模式）、7 态工控 `StatusCapsule`、`ImageViewer` 百兆大图后台降采样与矩阵缩放、`Splash 3.0` 仿 Mica 启动屏 |
| **即时主题与多语言** | 冻结色板原地切换（`Light` / `Dark` / `System`），无需重载样式字典；`LanguageManager` 中文地板兜底 + 运行时热切换与区域性同步 |
| **现代窗口与微交互** | Win11 系统圆角 / Mica / Acrylic、Win10 仿 Mica `WallpaperBackdrop`、`PopupMaterial` 弹出层材质、`FocusEffect` 统一输入焦点、`SlidingIndicator` 滑动指示条、`Skeleton` 骨架屏 |
| **性能与弱显卡友好** | `DeferredContent` 空闲/可见分批加载、`DataGrid` / `PropertyGrid` 虚拟化与延迟编辑器、`PackIcon` 冻结几何复用、`AnimationAssist` 在关闭系统动画或远程桌面时自动降级 |
| **零第三方运行时依赖** | `PF.UI.Shared` / `PF.UI.Controls` / `PF.UI.Resources` 严格单向分层、零第三方运行时依赖，不绑定特定 MVVM 框架，同时无缝适配 Prism 9 |
| **按需扩展的字体谱系** | 默认零配置使用系统字体（`Microsoft YaHei UI, Segoe UI`），提供思源黑体 / 思源宋体 / 霞鹜文楷三套独立 NuGet 字体包，单行覆写 `GlobalFontFamily` |

---

## 架构与分包体系

<p align="center">
  <img src="docs/images/architecture.svg" alt="PF.UI 3.0 架构与分包依赖图" width="100%" />
</p>

### 解决方案与 NuGet 分包

| 项目 / NuGet 包 | 版本策略 | 说明 | 文档 |
| :--- | :---: | :--- | :---: |
| **`PF.UI.Shared`** | `3.4.0`（核心锁定） | 底层工具集：33 个转换器、`ThemeManager`、`LanguageManager`、`AnimationAssist`、颜色/DPI/视觉树帮助类、Win32 Interop | [文档](./PF.UI.Shared/README.md) |
| **`PF.UI.Controls`** | `3.4.0`（核心锁定） | 自定义控件层：90+ 控件、28+ 附加属性、窗口材质、交互行为与命令（不含视觉模板） | [文档](./PF.UI.Controls/README.md) |
| **`PF.UI.Resources`** | `3.4.0`（核心锁定） | 主题资源层：深浅色板、全部样式与 `ControlTemplate`、`GlobalFontFamily`、内置中英文文案、启动屏 `Splash` | [文档](./PF.UI.Resources/README.md) |
| **`PF.UI.Fonts.SourceHan`** | 独立版本（可选） | 思源黑体 SC（无衬线 · 7 字重 · ~111 MB · SIL OFL 1.1） | [文档](./PF.UI.Fonts.SourceHan/README.md) |
| **`PF.UI.Fonts.SourceHanSerif`** | 独立版本（可选） | 思源宋体 SC（衬线 · 7 字重 · ~162 MB · SIL OFL 1.1） | [文档](./PF.UI.Fonts.SourceHanSerif/README.md) |
| **`PF.UI.Fonts.LXGW`** | 独立版本（可选） | 霞鹜文楷（楷体 · 3 字重 · ~76 MB · SIL OFL 1.1） | [文档](./PF.UI.Fonts.LXGW/README.md) |
| **`PF.UI`** | 不打包 | Prism 9 + DryIoc 演示应用，包含 65 个演示页与发版「回归点检」页 | [文档](./PF.UI/README.md) |

> **精确版本锁定（v3.0 起）**：`PF.UI.Shared`、`PF.UI.Controls`、`PF.UI.Resources` 的代码与 XAML 模板强绑定，三包共享 `Directory.Build.props` 中的 `PFUIVersion`，打包时自动写入精确版本依赖（`[3.4.0]`），防止只升级单个包导致运行时模板错配。

---

## 3 分钟快速上手

### 1. 安装核心 NuGet 包

```powershell
dotnet add package PF.UI.Controls --version 3.4.0
dotnet add package PF.UI.Resources --version 3.4.0
dotnet add package PF.UI.Shared --version 3.4.0

# 可选：按需安装一套开源嵌入式字体（黑 / 宋 / 楷三选一，不装则零配置使用系统字体）
# dotnet add package PF.UI.Fonts.SourceHan
```

### 2. 在 `App.xaml` 中引入主题字典

```xml
<Application.Resources>
    <ResourceDictionary>
        <ResourceDictionary.MergedDictionaries>
            <!-- ① 配色方案：Colors/Default.xaml（浅色）或 Colors/Dark.xaml（深色） -->
            <ResourceDictionary Source="pack://application:,,,/PF.UI.Resources;component/Colors/Default.xaml" />
            <!-- ② 控件模板、全部内置样式、附加属性与转换器预注册 -->
            <ResourceDictionary Source="pack://application:,,,/PF.UI.Resources;component/Themes/Default.xaml" />
            <!-- ③ 可选字体覆盖（必须放在 Themes/Default.xaml 之后） -->
            <!-- <ResourceDictionary Source="pack://application:,,,/PF.UI.Fonts.SourceHan;component/Fonts/SourceHan.xaml" /> -->
        </ResourceDictionary.MergedDictionaries>
    </ResourceDictionary>
</Application.Resources>
```

### 3. 在 XAML 中使用统一命名空间

引入单一 URI `xmlns:pf="https://powerfocus.com.cn/pf/ui"` 即可访问全部控件、转换器、交互行为与样式选择器（原 `clr-namespace` 写法完全兼容）：

```xml
<pf:Window
    x:Class="MyApp.MainWindow"
    xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
    xmlns:pf="https://powerfocus.com.cn/pf/ui"
    Title="PF.UI 示例"
    Width="960"
    Height="600">

    <StackPanel Margin="24">
        <!-- 图标、状态胶囊、标签与主按钮 -->
        <StackPanel Orientation="Horizontal" Margin="0,0,0,16">
            <pf:PackIcon Kind="CheckCircleOutline" Width="24" Height="24"
                         Foreground="{DynamicResource AccentTextBrush}" VerticalAlignment="Center" />
            <Label Margin="12,0,0,0" Style="{StaticResource StatusCapsule.Run}" Content="运行中" />
            <pf:Tag Margin="12,0,0,0" Content="可关闭标签" ShowCloseButton="True" />
            <Button Margin="12,0,0,0" Style="{StaticResource ButtonPrimary}" Content="保存配置" />
        </StackPanel>

        <!-- 时间区间选择器（5 种模式共享同一内核） -->
        <pf:DateTimeSelector Mode="Range" Margin="0,0,0,16" />

        <!-- 双向范围滑块与徽章 -->
        <pf:RangeSlider ValueStart="20" ValueEnd="80" Maximum="100" Margin="0,0,0,16" />
        <pf:Badge Status="Processing" ShowBadge="True" Background="{DynamicResource WarningBrush}"
                  HorizontalAlignment="Left">
            <TextBlock Text="设备监控" Padding="4,2" />
        </pf:Badge>
    </StackPanel>
</pf:Window>
```

---

## 主题、字体与多语言

### 深浅主题与表面色阶

<p align="center">
  <img src="docs/images/theme-palette.svg" alt="PF.UI 四种外观：微浮雕与扁平，各有浅色和深色" width="100%" />
</p>

运行时切换主题只需调用一行代码，**仅原地替换色板字典，不重载 `Themes/Default.xaml`**，切换无卡顿：

```csharp
using PF.UI.Shared.Data;
using PF.UI.Shared.Tools;

ThemeManager.ApplyTheme(ThemeMode.Dark);    // 深色主题（柔灰炭黑）
ThemeManager.ApplyTheme(ThemeMode.Light);   // 浅色主题
ThemeManager.ApplyTheme(ThemeMode.System);  // 跟随 Windows 系统深浅设置并自动响应变更

// 界面风格（3.2），与深浅主题互相独立，共四种组合
ThemeManager.ApplyStyle(UIStyle.Emboss);    // 微浮雕（默认）
ThemeManager.ApplyStyle(UIStyle.Flat);      // 扁平：纯色块，无高光和投影
ThemeTransition.Apply(UIStyle.Flat, button); // 同上，并从 button 处播放圆形扩散动画
```

需要过渡动画时改用 `ThemeTransition`：新主题从指定元素处以圆形扩散到整个窗口（默认 0.5 秒），系统关闭动画时自动直接切换：

```csharp
using PF.UI.Controls;

ThemeTransition.Apply(ThemeMode.Dark, ThemeButton);  // ThemeButton：触发切换的按钮
```

#### 品牌主色与界面密度（3.3）

```csharp
ThemeManager.ApplyAccent(Color.FromRgb(0x1D, 0x6F, 0xD8));  // 换品牌主色，与主题、风格互相独立
ThemeManager.ApplyAccent(null);                             // 恢复默认的绿色
ThemeTransition.Apply(Colors.SteelBlue, button);            // 换主色并播放扩散动画

ThemeManager.ApplyDensity(UIDensity.Touch);                 // 控件高度：Compact 28 / Standard 30（默认）/ Touch 44
```

- 主色只影响强调色：按钮、选中、焦点、进度条等。文字颜色会自动调整保证看得清；成功、警告、危险、信息的颜色不变。
- 文字直接压在 `PrimaryBrush` 上时，前景用 `PrimaryFillTextBrush`；压在主按钮底色 `DarkPrimaryBrush` 上时用 `OnPrimaryBrush`。
- 密度通过 `DefaultControlHeight`、`ControlPadding`、`TableRowHeight` 等尺寸键生效。页面里写死的高度和 `*.Small` 样式不会跟着变，需要跟随时用 `DynamicResource` 引用这些键。
- 两者都不会自己保存，程序启动时按保存的设置调用一次即可。

#### 控件质感：液态玻璃（3.4）

```csharp
ThemeManager.ApplyMaterial(UIMaterial.LiquidGlass);   // Standard 标准（默认）/ LiquidGlass 液态玻璃，与主题、风格、主色互相独立

// 全局参数：整个程序的玻璃一起变，已经显示的立即更新
LiquidGlassOptions.Motion = LiquidMotion.Stretch;     // 聚合动效：Random 随机（默认）/ Split 拉断 / Stretch 果冻 / Beads 水珠 / Condense 凝珠 / Bridge 搭桥
LiquidGlassOptions.Opacity = 0.8;                     // 不透明度 0～1，默认 1
LiquidGlassOptions.Refraction = 1.5;                  // 倍率 0～3，默认 1；同类的还有 Dispersion 色散、Blur 模糊、BezelWidth 弧面宽度、Highlight 高光、Shadow 投影
LiquidGlassOptions.Duration = 320;                    // 滑动时长，毫秒
```

- 打开后，侧边菜单、按钮组、胶囊选项卡、分页、步骤条、下拉列表（含搜索下拉、自动完成）和时间控件的选中块像水滴一样流到新的一项，普通选项卡的下划线拉长、断开再合上，Ribbon 的选中选项卡是一滴；开关、滑块数值提示、滚轮、图片工具条、回到顶部、放大镜也换成玻璃。滑块（含预览滑块）和颜色选择器的圆钮、对比滑块的手柄按住时变成镜片；区间滑块的两个数值靠近时融成一条；窗口内的通知以玻璃为底，同时最多 3 条，桌面通知不变。不调用 `ApplyMaterial` 的程序没有变化。
- 表格、树、`ListBox`、`ListView` 默认不变，要用时逐个打开：`<DataGrid pf:LiquidSelection.IsEnabled="True" />`。
- 抽屉和页内对话框默认不变，要用时设 `<pf:Drawer IsLiquidGlass="True">`、`<pf:DialogOverlay IsLiquidGlass="True">`，内容自己不要再设背景。
- 自己放一块玻璃用 `pf:LiquidGlass`，`Backdrop` 指向它背后的元素；浮在内容上的搜索框用 `SearchBarGlass` 样式。
- 没有完整显卡加速、远程桌面或关闭动画时自动按标准显示，原因见 `LiquidGlassSupport.FallbackReason`。
- 只能透出同一个窗口里的内容。背景每变一次玻璃都要重算，不要铺满页面，也不要盖在相机实时画面上。
- 设置页可以直接双向绑定：`Value="{Binding Path=(pf:LiquidGlassOptions.Refraction), Mode=TwoWay}"`。`LiquidGlassOptions.Reset()` 恢复默认。
- 质感和参数都不会自己保存，程序启动时按保存的设置赋值一次即可，写法见演示程序的 `LiquidGlassSettings.cs`。

#### 主题自定义工作流

```text
PF.UI.Resources/
├── Colors/
│   ├── Color/ColorDefault.xaml   ← 浅色原始色值（改配色只改这里）
│   ├── Color/ColorDark.xaml      ← 深色原始色值
│   ├── Default.xaml              ← 浅色冻结画刷字典（由脚本自动生成，勿手改）
│   ├── Dark.xaml                 ← 深色冻结画刷字典（由脚本自动生成，勿手改）
│   ├── FlatDefault.xaml / FlatDark.xaml ← 扁平风格的浅色 / 深色（色值在 Color/ColorFlat*.xaml）
└── Themes/
    ├── Basic/                    ← 原子资源：Brushes / Converters / Effects / Fonts / Geometries / Sizes / Strings
    ├── Styles/Base & Custom/     ← 控件基础样式与定制样式（改模板只改这里）
    └── Default.xaml              ← XAMLTools.MSBuild 构建期自动合并产物（勿手改）
```

修改 `Colors/Color/*.xaml` 后，在仓库根目录执行以下命令同步生成四套一一对应的冻结画刷字典（缺键会自动报错）：

```powershell
python tools/generate-palette.py
```

### 可选字体包（黑 / 宋 / 楷）

所有内置样式均绑定 `{DynamicResource GlobalFontFamily}`。三套可选字体包互斥，按需择一即可：

| 字体包 | 字体族 | 字重数量 | 字体大小 | 适用风格 |
| :--- | :--- | :---: | :---: | :--- |
| 默认（不装字体包） | `Microsoft YaHei UI, Segoe UI` | 系统自带 | 0 MB | 零配置轻量部署 |
| `PF.UI.Fonts.SourceHan` | 思源黑体 SC | 7 字重（250~900） | ~111 MB | 现代中性，工控/企业首选 |
| `PF.UI.Fonts.SourceHanSerif` | 思源宋体 SC | 7 字重（250~900） | ~162 MB | 正式衬线，报表与阅读界面 |
| `PF.UI.Fonts.LXGW` | 霞鹜文楷 | 3 字重（300~500） | ~76 MB | 温润书卷感，轻量展示应用 |

> 表中是字体原始大小。字体包只含一套 `net8.0-windows` 程序集，net8 与 net10 项目都可直接引用；压缩后的 NuGet 包分别约为 95 MB / 140 MB / 40 MB。

### 运行时多语言（`LanguageManager`）

控件库内置文案（`Lang.*`）以简体中文作为「地板」烘入 `Themes/Default.xaml`，并随包提供 `Languages/en-US.xaml`。缺失的翻译键自动回落到基准语言，不会出现空白：

```csharp
using PF.UI.Shared.Tools;

// 启动时注册业务侧语言包（同语言可注册多份，后注册者优先）
LanguageManager.Register("en-US", new Uri("pack://application:,,,/MyApp;component/Languages/en-US.xaml"));

// 运行时热切换；syncCulture: true 时同步 CultureInfo，使日历/日期控件的年月与星期一并更新
LanguageManager.Apply("en-US", syncCulture: true);

// C# 侧取文案（与 XAML 共用同一份字典）
string confirmText = LanguageManager.GetString("Lang.Confirm", "确认");
```

---

## 特色能力速览

### 1. 时间区间选择器 `DateTimeSelector 3.0`

<p align="center">
  <img src="docs/images/datetime-modes.svg" alt="DateTimeSelector 3.0 五种交互模式" width="100%" />
</p>

<p align="center">
  <img src="docs/images/preview-datetime.png" alt="DateTimeSelector 3.0 实拍效果" width="100%" />
</p>

- **统一内核**：起止时间、9 个内置快捷区间（`Presets`）、当前选中快捷项（`ActivePreset`）、范围与最大跨度校验（`MinDate` / `MaxDate` / `MaxSpan` / `HasError` / `ErrorText`）、是否含秒（`ShowSeconds`）仅维护一套状态。
- **跨午夜产线班次**：在应用启动时配置一次即可全项目生效，跨午夜夜班自动归属开班日期：
  ```csharp
  DateTimeSelector.DefaultShifts.Add(
      new ShiftDefinition("N", "夜班", TimeSpan.FromHours(20), TimeSpan.FromHours(8)));
  ```
- **快捷区间刷新**：选中快捷区间后记录具体起止点，查询前可调用 `RefreshPreset()` 按当前时刻重算；`Split` 模式设置 `UseWheelPopup="True"` 也可启用触控滚轮弹层。

### 2. 现代化窗口、半透明材质与启动屏 `Splash 3.0`

<p align="center">
  <img src="docs/images/preview-window-splash.png" alt="Splash 3.0 与半透明窗口效果" width="100%" />
</p>

| 能力 | 用法与说明 |
| :--- | :--- |
| **Win11 原生特性** | `pf:Window` 默认启用系统圆角与跟随主题的深色标题栏，提供 `CornerPreference`、`UseDarkTitleBar`、`IsSnapLayoutEnabled`（Win10 及更早系统自动安全忽略） |
| **半透明窗口材质** | 设置 `BackdropType="Acrylic"` 或 `"Mica"`，通过 `MaterialOpacity`（默认 `0.3`）控制主题着色浓度；Win11 22H2+ 用系统材质与原生圆角阴影，Win10 1809+ 自动降级为系统模糊；远程桌面/关闭透明效果/软件渲染时自动回到实底，页面透明底色应监听 `IsMaterialActive` 同步切换 |
| **Win10 可用的仿 Mica** | `WallpaperBackdrop.Attach(window, tintOpacity)` 读取桌面壁纸缩略模糊一次，按窗口屏幕坐标裁切并叠加主题色；不依赖系统模糊、永不发黑，在 Win10 / 远程桌面 / 软渲染下表现一致 |
| **弹出层材质** | `PopupMaterial.IsEnabled = true` 全局开启（默认关），为右键菜单、ToolTip、下拉框、Growl 与对话框遮罩启用半透明材质；单控件可用 `pf:PopupMaterial.UseMaterial` 局部覆盖 |
| **启动屏 `Splash 3.0`** | 默认 `WindowMode="Auto"`（Win11 22H2+ 优先半透明磨砂，Win10 与受限环境自动切仿 Mica `Wallpaper`，亦可选 `MaterialCard` / `SystemSolid`）；内置 `LogoSource`、`Progress` 与 5 项独立动效开关（入场、LOGO 扫光、背景流光、状态过渡、退场） |

### 3. 微交互、骨架屏与工控性能工具箱

| 功能 | XAML / C# 用法 | 说明 |
| :--- | :--- | :--- |
| **统一输入焦点** | `pf:FocusEffect.Mode="Underline \| Border \| None"` | 可继承；覆盖全部输入控件，默认底部 2px 主色线由中心展开，`BorderElement.IsFocusAnimationEnabled="False"` 可关闭动画 |
| **平滑选中指示** | `pf:SlidingIndicator.IsAnimated="True \| False"` | `TabControl`、`SideMenu`（含跨分组）、单选 `ButtonGroup` 选中指示平滑滑动与圆角插值 |
| **展开 / 入场 / 滚动数字** | `pf:ExpandAnimation.IsEnabled` · `pf:EntranceAnimation.IsEnabled` · `pf:NumberRoll.Value` | Expander/TreeView/PropertyGrid 展开箭头旋转与内容滑入；面板首屏子项依次入场；数值跳变平滑滚动 |
| **骨架屏** | `<pf:SkeletonPanel IsLoading="{Binding IsBusy}" PlaceholderTemplate="{StaticResource SkeletonTableTemplate}">` | 全局共享单时钟扫光，支持预设表格/卡片模板及自定义 `pf:Skeleton`（`Text` / `Rect` / `Circle`） |
| **按需分批加载** | `<pf:DeferredContent Mode="Idle \| WhenVisible"><DataTemplate>...</DataTemplate></pf:DeferredContent>` | 将大页面按章节拆分，在 UI 线程空闲或滚入视口附近时分批（约 8ms/批）构建，消除切页卡顿；支持 `LoadNow()` |
| **大图查看模式** | `<pf:ImageViewer DecodeMaxSide="4096" />` | 后台降采样解码不锁原图文件、LRU 内存缓存可控（`DecodeCacheBudgetBytes` / `TrimDecodeCache`），缩放平移走 `MatrixTransform` 零重排 |
| **动画降级与限帧** | `AnimationAssist.ForceDisabled = true` · `ConfigHelper.Instance.SetTimelineFrameRate(30)` | 自动检测 Windows「动画效果」开关与远程桌面会话；工控机可在启动前统一限帧 30 FPS |
| **空状态与列表增强** | `pf:Empty.ShowEmpty="True"` · `pf:DataGridAttach.IsRowRippleEnabled` · `pf:ProgressBarAttach.SmoothValue` | 列表/表格无数据时居中淡入空状态；可选进度平滑与新增行淡入（高频日志表建议保持关闭） |

### 4. Prism 9 对话框与区域切页

```csharp
// 模式 1：DialogOverlay 页内遮罩（同视觉树，支持 BackdropMode="Blur" 静态模糊背景）
var frame = new DialogFrame { Header = "确认操作", Content = ... };
var result = await DialogOverlay.Show(frame, "MainOverlayToken");

// 模式 2：Prism IDialogService 独立窗口（继承 pf:Window）
containerRegistry.RegisterDialogWindow<PFDialogWindow>();
containerRegistry.RegisterDialog<MyDialogView, MyDialogViewModel>("MyDialog");
_dialogService.ShowDialog("MyDialog", parameters, r => { /* ... */ });
```

```xml
<!-- Prism 区域切页：支持 FadeSlideUp（淡入上移 12px），自动遵循 AnimationAssist -->
<pf:TransitioningContentControl
    TransitionMode="FadeSlideUp"
    prism:RegionManager.RegionName="MainRegion" />
```

---

## 完整控件与资源清单

<p align="center">
  <img src="docs/images/preview-controls-gallery.png" alt="PF.UI 控件画廊" width="100%" />
</p>

<details>
<summary><strong>点击展开：90+ 自定义控件、32 个原生样式、28+ 附加属性、33 个转换器与交互行为</strong></summary>

### 自定义控件（90+）

| 分类 | 控件列表 |
| :--- | :--- |
| **按钮** | `ProgressButton` `SplitButton` `ButtonGroup` `ContextMenuButton` `ContextMenuToggleButton` `Shield` |
| **文本输入** | `TextBox` `WatermarkTextBox` `SearchBar` `PasswordBox` `PinBox` `DateTimeSegmentBox` |
| **选择器** | `ComboBox` `AutoCompleteTextBox` `CheckComboBox` `SearchComboBox` `NumericUpDown` `DatePicker` `DateTimePicker` `TimePicker` `ColorPicker` `ImageSelector` |
| **时间与工控区间** | `DateTimeSelector` `RangeCalendar` `ShiftRangePicker` `WheelPicker` `Clock` `ListClock` `FlipClock` `CalendarWithClock` `CalendarWithListClock` |
| **布局面板** | `FlexPanel` `HoneycombPanel` `CirclePanel` `UniformSpacingPanel` `WaterfallPanel` `RelativePanel` `SimplePanel` `SimpleStackPanel` `ClipGrid` `ElasticPadding` `Col` `Row` `ElementGroup` |
| **导航** | `SideMenu` `StepBar` `Drawer` `DrawerContainer` `Pagination` `Ribbon` `TabControl` `SlidingTabContainer` `SlidingIndicator` |
| **反馈与浮层** | `Badge` `Card` `Growl` `Notification` `Poptip` `Divider` `Empty` `Magnifier` `ConfettiCannon` `ChatBubble` `DialogOverlay` `DialogFrame` |
| **加载、进度与骨架** | `LoadingCircle` `LoadingLine` `CircleProgressBar` `WaveProgressBar` `Skeleton` `SkeletonPanel` `DeferredContent` |
| **图像与媒体** | `ImageViewer` `CoverFlow` `CoverView` `Screenshot` `ScreenshotWindow` |
| **液态玻璃** | `LiquidGlass` `LiquidRim`（附加属性 `LiquidSelection`） |
| **图标与动画** | `PackIcon`（7400+ 图标）`Ripple` `TransitioningContentControl` `AnimationPath` `Sprite` `RunningBlock` `ToggleBlock` |
| **标签、评分与滑块** | `Tag` `TagContainer` `Rate` `RateItem` `PreviewSlider` `RangeSlider` `CompareSlider` |
| **属性与窗口** | `PropertyGrid`（11 种内置延迟编辑器）`Window` `BlurWindow` `GlowWindow` `Splash` |
| **文本与装饰** | `HighlightTextBlock` `OutlineText` `SimpleText` `DashedBorder` `BlendEffectBox` `GotoTop` `Watermark` `ScrollViewer` |

### 原生控件样式重写（32 个）与工控状态样式

`Button` `ToggleButton` `RepeatButton` `CheckBox` `RadioButton` `TextBox` `PasswordBox` `ComboBox` `ListBox` `ListView` `DataGrid` `TreeView` `Menu` `ContextMenu` `ToolBar` `StatusBar` `TabControl` `Expander` `GroupBox` `Label` `TextBlock` `Slider` `ProgressBar` `ScrollViewer` `ToolTip` `Separator` `DatePicker` `Calendar` `RichTextBox` `GridSplitter` `Frame` `Window`

- **工控状态胶囊**（用于 `Label`）：`StatusCapsule.Run` / `Standby` / `Pause` / `Alarm` / `OK` / `NG` / `Offline`

### 常用附加属性（28+ 类）

| 类名 | 典型功能 |
| :--- | :--- |
| `InfoElement` / `TitleElement` | 输入控件标题、占位符、必填标记、清除按钮（支持继承） |
| `BorderElement` | `CornerRadius` 继承链、`Circular` 正圆、`IsFocusAnimationEnabled` |
| `FocusEffect` | 统一输入焦点效果（`Underline` / `Border` / `None`） |
| `WindowAttach` / `PopupMaterial` | 拖窗区域 `IsDragElement`、`IgnoreAltF4`、`HideWhenClosing`、弹出层材质开关 |
| `ScrollViewerAttach` | `AutoHide`、`Orientation` 横向滚轮、`IsDisabled` 防穿透 |
| `DataGridAttach` / `ListBoxAttach` | `IsRowRippleEnabled`、`FadeInNewRows`、`FadeInNewItems`、`SelectionUnit` |
| `IconElement` / `RippleAssist` | 模板矢量图标注入、涟漪扩散与松手铺满时长控制 |
| `ExpandAnimation` / `EntranceAnimation` / `NumberRoll` | 展开过渡、子项依次入场、数字滚动 |

### 值转换器（33 个，其中 31 个预注册）

引入主题后，下列转换器已注册为 `StaticResource`，可直接使用：
`Boolean2BooleanReConverter` · `Boolean2StringConverter` · `Boolean2VisibilityConverter` · `Boolean2VisibilityReConverter` · `BooleanArr2BooleanConverter` · `BooleanArr2VisibilityConverter` · `Object2BooleanConverter` · `Object2BooleanReConverter` · `Object2VisibilityConverter` · `Object2VisibilityReConverter` · `Object2StringConverter` · `String2VisibilityConverter` · `String2VisibilityReConverter` · `Int2StringConverter` · `Long2FileSizeConverter` · `Number2PercentageConverter` · `DoubleMinConverter` · `Double2GridLengthConverter` · `DateTimeToStringConverter` · `Color2HexStringConverter` · `HsbToColorConverter` · `HsbLinearGradientConverter` · `BorderClipConverter` · `BorderCircularConverter` · `BorderCircularClipConverter` · `CornerRadiusSplitConverter` · `ThicknessSplitConverter` · `TreeViewItemMarginConverter` · `RectangleCircularConverter` · `MenuScrollingVisibilityConverter` · `DataGridSelectAllButtonVisibilityConverter`。

其余转换器（如 `Color2ChannelAConverter`）没有预注册，使用时需自行在资源中声明。

### 交互行为与内置命令

- `EventToCommand`（弱事件订阅）、`RoutedEventTrigger`、`MouseDragElementBehavior`、`FluidMoveBehavior`
- `ControlCommands`（30+ 路由命令 + `CloseWindow` / `ShutdownApp` / `OpenLink` / `PushMainWindow2Top` / `StartScreenshot`）

> **关于 `Interaction.Triggers` 的选用**：本库内置零依赖的 `pf:Interaction`（供内置模板使用），而 Prism.Wpf 会间接引入 `Microsoft.Xaml.Behaviors.Wpf`。两套行为系统互不识别，**同一个元素上请只使用其中一套**；配合本库控件时推荐优先使用 `pf:` 命名空间。

</details>

---

## 运行演示应用与本地打包

### 运行演示应用

解决方案文件为 [`PF.UI.slnx`](./PF.UI.slnx)（需 Visual Studio 2022 17.13+ 或 JetBrains Rider）。目标框架由 `Directory.Build.props` 中的 `PFDotNet` 控制（`all` 默认同时编译 net8 与 net10；也可传 `8` 或 `10`）：

```powershell
# 还原与构建（仅装了 .NET 8 SDK 的机器追加 -p:PFDotNet=8）
dotnet restore
dotnet build

# 启动演示程序（涵盖 65 个演示页与发版前「回归点检」页）
dotnet run --project PF.UI -f net8.0-windows
# 或在 .NET 10 环境下运行
dotnet run --project PF.UI -f net10.0-windows
```

> 发版前请打开演示程序的 **「回归点检」** 页面，在 `net8.0-windows` / `net10.0-windows` 与浅色/深色两套主题下逐项验证。

### 构建 NuGet 包

`Release` 配置会自动打包全部可发布项目，并将 `.nupkg` 统一输出到仓库根目录的 `nupkg/`：

```powershell
dotnet build -c Release
# 生成产物（核心三包默认同时内含 lib/net8.0-windows 与 lib/net10.0-windows，字体包只含 net8.0-windows）：
#   nupkg/PF.UI.Shared.3.4.0.nupkg
#   nupkg/PF.UI.Controls.3.4.0.nupkg
#   nupkg/PF.UI.Resources.3.4.0.nupkg
#   nupkg/PF.UI.Fonts.*.nupkg
```

---

## 从 2.x 升级到 3.0

<details>
<summary><strong>点击展开：3.0 破坏性变更与完整迁移检查清单</strong></summary>

### 1. 版本号与依赖策略
- `PF.UI.Shared`、`PF.UI.Controls`、`PF.UI.Resources` 统一为 `3.4.0` 且采用精确依赖 `[3.4.0]`，必须三包同步升级。

### 2. 已移除的控件、资源与类型（升级前请全局检索）
- **控件**：`pf:Chip`（改用 `pf:Tag`）、`PopupWindow`（改用 Prism 对话框或 `pf:Window`）、`pf:NotifyIcon`（改用 WinForms `NotifyIcon`）。
- **转换器**：`NullableToVisibilityConverter`、`NullableToVisibilityReConverter`、`BrushRoundConverter`。
- **资源键与图片**：`06_DrawingImages.xaml` 全部键、`05_Geometries.xaml` 中 44 个未用几何（保留 `ConfigGeometry`）、`07_Paths.xaml` 中 17 个路径样式（保留 `ClosePathStyle`）、资源包中 16 张旧演示图（`Images/PNG/1.png~11.png`、`DevOps-*.png`）。应用图标请统一用 `pf:PackIcon`。
- **附加属性**：`EdgeElement.TopContent` / `RightContent` / `BottomContent`、`IconElement.Image`、`InfoElement.MaxContentHeight`。
- **命名空间与移植残留**：
  - `MaterialColors` 移至演示程序；`FullScreenHelper` 移至 `PF.UI.Shared.Tools.Helper`；`GlowEdge` 等 5 个 `GlowWindow` 内部类型移至 `PF.UI.Controls`。
  - 移除零引用残留：`MessageBoxInfo`、`OperationResult`、`ResultType`、`ColorRange`、`HatchBrushGenerator`、`HatchStyle`、`ImageCodecInfo`、`ComparerGenerator`、`DateTimeRangeComparer`、`IconHelper`、`SecurityHelper`、`InputClickHelper`、`SplashScreenHelper`、`GlobalShortcut`、`KeyboardHook`、`ClipboardHook`、`SystemMenuHook`、`ISingleOpen`、`SingleOpenHelper`、`SpeTextBlock` 及对应 Win32 P/Invoke。

### 3. 外观与默认行为变更
- **色板**：深色底色由纯黑改为深灰 `#181A1D`；`PrimaryBrush` 等状态画刷与 `TitleBrush` 由渐变改为纯色；新增 `Surface0~3Brush`、`FloatingSurfaceBrush`、`BorderStrongBrush`、`On*Brush`、`*TextBrush`、`FocusBrush`。
- **`DateTimeSelector`**：默认样式换新（高度约增加 20px，移除默认 `Margin="8,0"`）；如需 2.x 原外观请使用 `DateTimeSelectorLegacyStyle` / `DateTimeSelectorLegacyCardStyle` / `DateTimeSelectorLegacyCardHorizontalStyle`；起止时间默认改为控件创建时的当天整天；点击快捷区间时 `TimeRangeChanged` 只触发一次。
- **`Splash`**：默认 `WindowMode="Auto"`、`MessageType` 默认由 `Success` 改为 `Info`；开启 `EnableExitAnimation` 时 `ShowDialog` 晚约 0.3s 返回。
- **`SideMenu`**：点击后立即触发选中与导航，不等涟漪动画；需要等涟漪铺满再导航时设置 `SideMenu.SelectionDelay="150"`（毫秒）。选中仍不是在点击事件内同步完成，依赖“点击后立即同步读 `IsSelected`”的代码请改为订阅 `Selected` / `SelectionChanged`。
- **`PropertyGrid`**：编辑器改为首次显示时延迟创建，该项显示前 `PropertyItem.EditorElement` 为 `null`。
- **`DataGrid`**：行高 44 → 36（Small 24 → 28）、选中改为浅主色底 + 左侧 3px 主色条；`IsRowRippleEnabled` 恢复默认开启。
- **输入控件**：默认边框 `InputBorderBrush` 是渐变画刷（底边更深），在代码中把 `BorderBrush` 强转为 `SolidColorBrush` 会抛异常。
- **状态 `Label` 与 `StatusCapsule`**：由实底改为状态色浅底 + 同色文字；叠在图片或彩色背景上时请自行设置实底 `Background`。
- **`Tag` 与开关**：`Tag` 高度 30 → 26，`ToggleButtonSwitch` 高度 24 → 20；`Tag` 的 `Header` 徽章随文字变宽，不再固定为圆形。
- **浅色主题**：文字与边框改为冷灰色系；新增 `*TintBrush`、`InputBorderBrush`、`ControlElevationBorderBrush`、`FloatingBorderBrush`。
- **内置几何图标**：10 个常用几何（箭头、对勾、关闭等）换成与 `PackIcon` 同一套图形，直接引用这些资源键的页面外观会随之变化。
- **`FlexPanel`**：不换行时，交叉轴的靠下与居中改为按整个面板的高度对齐。

</details>

---

## 许可证与版权

本项目基于 [MIT License](./LICENSE) 开源发布。内嵌字体包遵循各自的 **SIL Open Font License 1.1**（见各字体包内 `LICENSE-OFL.txt`）。

Copyright © 2025 **聚力智能（PowerFocus）** · 仓库地址：[Gitee / pf.-ui.-shell](https://gitee.com/PowerFocus/pf.-ui.-shell.git)
