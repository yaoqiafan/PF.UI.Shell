# PF.UI.Controls

PF.UI 组件库的自定义控件层。依赖 `PF.UI.Shared`，本身不含视觉样式（样式定义在
[`PF.UI.Resources`](../PF.UI.Resources/README.md) 中），需配合该包的主题字典使用才能看到
预期外观。

## 安装

```powershell
dotnet add package PF.UI.Controls
dotnet add package PF.UI.Resources   # 提供样式，二者需搭配使用
```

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
| `Loading/` | 加载指示器（LoadingLine、LoadingCircle） |
| `Other/` | Notification、PackIcon、Ripple、Poptip、DialogFrame/Overlay 等 |
| `Panel/` | 布局面板 |
| `PropertyGrid/` | 属性网格 |
| `Ribbon/` | 功能区控件 |
| `Screenshot/` | 截图窗口 |
| `SideMenu/` | 侧边导航菜单 |
| `Slider/` | RangeSlider、CompareSlider |
| `StepBar/` | 步骤条 |
| `TabControl/` | 增强 TabControl |
| `Tag/` | 标签/徽章类控件（Chip、Tag、Badge） |
| `Text/` | 文本效果、高亮文本块 |
| `Time/` | Clock、FlipClock、TimeBar 等时间类控件 |
| `Window/` | GlowWindow、BlurWindow、自定义 `Window` 基类、PopupWindow |

`Interactivity/` 目录额外提供移植自 Expression.Interactions / Windows.Interactivity 的行为
（`EventToCommand` 及内置命令：`CloseWindowCommand`、`ShutdownAppCommand` 等）。

## 依赖链

```
PF.UI.Controls → PF.UI.Shared
```

零第三方 NuGet 运行时依赖。
