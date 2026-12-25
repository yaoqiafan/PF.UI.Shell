# PF.UI

PF.UI 组件库的演示应用（Prism 9 + DryIoc Bootstrapper），用于本地预览控件库的全部效果，
**不打包发布到 NuGet**（`IsPackable=false`）。消费方接入组件库时应引用
[`PF.UI.Controls`](../PF.UI.Controls/README.md)、[`PF.UI.Resources`](../PF.UI.Resources/README.md)、
[`PF.UI.Shared`](../PF.UI.Shared/README.md)，以及可选的
[`PF.UI.Fonts.SourceHan`](../PF.UI.Fonts.SourceHan/README.md)，而不是引用本项目。

## 运行

```powershell
cd PF.UI.Shell
dotnet run --project PF.UI
```

启动后左侧导航栏可切换60 多个演示页面，涵盖按钮、输入、数据展示、布局、导航、反馈、
对话框、图标动画、标签评分、滑块、时间、附加属性、转换器、交互行为、窗口、图像等分类。

## App.xaml 资源槽位

```xml
<Application.Resources>
    <ResourceDictionary>
        <ResourceDictionary.MergedDictionaries>
            <ResourceDictionary>  <!-- [0] 皮肤：Colors/Dark.xaml -->
            <ResourceDictionary>  <!-- [1] 主题：Themes/Default.xaml -->
            <ResourceDictionary Source=".../PF.UI.Fonts.LXGW;.../LXGW.xaml" />  <!-- [2] 字体（可选；思源黑体那一行注释着，可换用） -->
        </ResourceDictionary.MergedDictionaries>
    </ResourceDictionary>
</Application.Resources>
```

`App.xaml.cs` 中的 `UpdateSkin(string str)` 调用 `ThemeManager.ApplyTheme`，只替换槽 [0] 的色板，实现
运行时换肤，`ColorDemoView` 页面可直接体验。字体槽 [2] 是纯覆盖关系，注释掉对应引用即可回退
系统字体，不影响其余功能。

## 依赖

```
PF.UI
├── PF.UI.Controls
├── PF.UI.Resources
├── PF.UI.Fonts.LXGW（可选，霞鹜文楷，演示程序当前使用）
└── PF.UI.Fonts.SourceHan（可选，思源黑体）
```
