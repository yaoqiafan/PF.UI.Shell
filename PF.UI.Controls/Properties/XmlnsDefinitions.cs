using System.Windows.Markup;

// 统一 XAML 命名空间：下游可写 xmlns:pf="https://powerfocus.com.cn/pf/ui"，
// 一个前缀即可引用控件（PF.UI.Controls）、转换器与工具（PF.UI.Shared）和样式选择器（PF.UI.Resources）。
// 原 clr-namespace 写法继续可用。该 URI 发布后即为公开约定，不再修改。
[assembly: XmlnsDefinition("https://powerfocus.com.cn/pf/ui", "PF.UI.Controls")]
[assembly: XmlnsPrefix("https://powerfocus.com.cn/pf/ui", "pf")]
