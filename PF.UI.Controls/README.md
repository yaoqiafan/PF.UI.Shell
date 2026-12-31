# PF.UI.Controls

PF.UI 组件库的自定义控件层。依赖 `PF.UI.Shared`，本身不含视觉样式（样式定义在
`PF.UI.Resources` 中），需配合该包的主题字典使用才能看到
预期外观。

## 安装

```powershell
dotnet add package PF.UI.Controls
dotnet add package PF.UI.Resources   # 提供样式，二者需搭配使用
```

> **3.0 起三包版本锁定**：`PF.UI.Shared`、`PF.UI.Controls`、`PF.UI.Resources` 使用同一版本号并精确依赖
> （`[x.y.z]`，与包版本相同），升级时必须一起升。同时提供 `net8.0-windows` 与 `net10.0-windows` 两套程序集。

## 控件分类

| 目录 | 内容 |
|---|---|
| `Attach/` | 附加属性（BorderElement、TitleElement、WindowAttach 等） |
| `Base/` | 基础控件封装 |
| `Block/` | ToggleBlock 等块状控件 |
| `Button/` | 各类按钮（含 SplitButton、ProgressButton） |
| `Drawer/` | 侧边抽屉容器 |
| `Growl/` | 消息通知（Growl、GrowlWindow） |
| `Image/` | ImageViewer、ImageSelector |
| `Input/` | AutoCompleteTextBox、CheckComboBox、SearchComboBox 等增强输入控件 |
| `LiquidGlass/` | 液态玻璃：`LiquidGlass` 控件、`LiquidSelection`（表格、树的水滴选中）、`LiquidGlassOptions`（动效、不透明度、折射等全局参数）、`LiquidGlassSupport`（退回状态），着色器源码在 `Shaders/` |
| `Loading/` | 加载指示器（LoadingLine、LoadingCircle） |
| `Other/` | Notification、PackIcon、Ripple、Poptip、DialogFrame/Overlay、DeferredContent 等 |
| `Panel/` | 布局面板 |
| `PropertyGrid/` | 属性网格 |
| `Ribbon/` | 功能区控件 |
| `Screenshot/` | 截图窗口 |
| `SideMenu/` | 侧边导航菜单 |
| `Skeleton/` | 骨架屏（Skeleton、SkeletonPanel） |
| `Slider/` | RangeSlider、CompareSlider |
| `StepBar/` | 步骤条 |
| `TabControl/` | 增强 TabControl |
| `Tag/` | 标签/徽章类控件（Tag、Badge） |
| `Text/` | 文本效果、高亮文本块 |
| `Time/` | DateTimeSelector（5 种模式）、RangeCalendar、ShiftRangePicker、WheelPicker、Clock、FlipClock 等 |
| `Window/` | GlowWindow、BlurWindow、自定义 `Window` 基类、窗口材质（WindowMaterial、WallpaperBackdrop、PopupMaterial）、ThemeTransition |

`Interactivity/` 目录额外提供移植自 Expression.Interactions / Windows.Interactivity 的行为
（`EventToCommand` 及内置命令：`CloseWindowCommand`、`ShutdownAppCommand` 等）。

## 依赖链

```
PF.UI.Controls → PF.UI.Shared
```

零第三方 NuGet 运行时依赖。
