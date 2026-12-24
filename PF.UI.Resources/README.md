# PF.UI.Resources

PF.UI 组件库的主题资源层：深色/浅色主题字典、图标、图片资源，以及全局字体机制
（`GlobalFontFamily`）。依赖 `PF.UI.Controls`（控件样式的 `TargetType` 需要引用其中的控件类型），
零第三方运行时依赖（`XAMLTools.MSBuild` 仅在构建期生效）。

## 安装

```powershell
dotnet add package PF.UI.Resources
```

> **3.0 起三包版本锁定**：`PF.UI.Shared`、`PF.UI.Controls`、`PF.UI.Resources` 使用同一版本号并精确依赖
> （`[3.1.0]`），升级时必须一起升。同时提供 `net8.0-windows` 与 `net10.0-windows` 两套程序集。

## 引入主题（App.xaml）

```xml
<Application.Resources>
    <ResourceDictionary>
        <ResourceDictionary.MergedDictionaries>
            <!-- 配色方案：Colors/Default.xaml（浅色）或 Colors/Dark.xaml（深色）-->
            <ResourceDictionary Source="pack://application:,,,/PF.UI.Resources;component/Colors/Dark.xaml" />
            <!-- 控件模板 + 全部内置样式 -->
            <ResourceDictionary Source="pack://application:,,,/PF.UI.Resources;component/Themes/Default.xaml" />
        </ResourceDictionary.MergedDictionaries>
    </ResourceDictionary>
</Application.Resources>
```

运行时切换深浅主题用 `ThemeManager.ApplyTheme(ThemeMode.Dark)`（`PF.UI.Shared.Tools`），只替换色板字典。

`Themes/Default.xaml` 是构建期由 `Themes/**/**/*.xaml` 自动合并生成的产物（`XAMLTools.MSBuild`），
**不要手动编辑这个文件**——需要改样式时改对应的源文件（`Themes/Basic/`、`Themes/Styles/Base/`、
`Themes/Styles/Custom/`），下次构建会自动重新生成。

## 全局字体机制

内置样式的 `FontFamily` 统一绑定到一个键：

```xml
<FontFamily x:Key="GlobalFontFamily">Microsoft YaHei UI, Segoe UI</FontFamily>
```

默认回退系统字体，零配置可用。若需要统一换成思源黑体，引用可选的
`PF.UI.Fonts.SourceHan` 包并在 `App.xaml` 中追加一条
`MergedDictionaries` 即可覆盖，具体用法见该包的 README。

`GlobalFontFamily` 已批量注入到 767 处内置样式中（`Themes/**/**/*.xaml` 源文件里能直接搜到
`<Setter Property="FontFamily" .../>`），新增自定义样式时建议同样显式设置该 Setter，而不是
仅依赖属性继承——继承在跨越独立 `Window` 边界（弹窗、悬浮通知等）时不可靠。

## v3.0.0 破坏性变更

- **三包必须一起升级到 3.0.0**，见上文版本锁定说明。
- **移除**：`Chip`（改用 `Tag`）、`PopupWindow`（改用 `pf:Window` 或对话框）的样式；3 个转换器键
  （`NullableToVisibilityConverter`、`NullableToVisibilityReConverter`、`BrushRoundConverter`）；大部分旧几何、
  图标图片和路径资源，应用图标请统一用 `pf:PackIcon`。
- **色板**：深色底色由纯黑改为深灰 `#181A1D`；`PrimaryBrush` 等状态画刷由渐变改为纯色。
- **`DateTimeSelector`** 默认外观换新；要保留 2.x 外观，用 `DateTimeSelectorLegacyStyle`、
  `DateTimeSelectorLegacyCardStyle` 或 `DateTimeSelectorLegacyCardHorizontalStyle`。
- **`DataGrid`** 行高 44 → 36，行点击水波纹默认开启；打开网格线时颜色跟随主题（原先是纯黑）。
- **`Splash`** 默认 `WindowMode="Auto"`，`MessageType` 默认由 `Success` 改为 `Info`。

完整清单见 NuGet 包的发布说明（Release Notes）。

## v2.0.0 破坏性变更

7 个从未真正生效的字体键（`Source_Han_Sans_SC_Bold` 等，原 URI 缺少 `#FamilyName`，一直静默
回退系统字体）已移除，随附思源黑体 otf 文件也已整体移至 `PF.UI.Fonts.SourceHan` 独立包。

## 目录结构

```
Themes/
├── Basic/              → 原子资源：Brushes、Converters、Effects、Fonts、Geometries、Sizes...
├── Styles/Base/         → 各控件的基础样式（xxxBaseStyle）
├── Styles/Custom/       → 具体控件的完整样式与 ControlTemplate
└── Default.xaml         → 构建期自动生成，勿手改
Colors/                  → 浅色/深色配色方案
Images/、SplashWindow/   → 图标、图片、启动画面
```
