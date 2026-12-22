using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using Prism.Mvvm;

namespace PF.UI.ViewModels.Demos
{
    /// <summary>
    ///     发版前回归点检页：逐项打开对应演示页人工确认，代替单独的测试项目。
    ///     每批改动把新的点检项追加到 <see cref="Items" />，并写明改动批次。
    /// </summary>
    public class RegressionCheckViewModel : DemoViewModelBase
    {
        public RegressionCheckViewModel()
        {
            foreach (var item in Items)
                item.PropertyChanged += Item_PropertyChanged;

            // 本页样例：同一个集合同时绑给 SearchComboBox 和右侧 ListBox，
            // 搜索时 ListBox 不应被一起过滤
            foreach (var city in new[] { "北京", "上海", "广州", "深圳", "杭州", "成都", "武汉", "西安", "苏州", "南京", "重庆", "天津" })
                SharedCities.Add(city);
        }

        public ObservableCollection<RegressionCheckItem> Items { get; } = new()
        {
            // ── review/perf-bugfix 分支带入的修复 ──
            new("修复分支", "窗口", "全屏切换", "进入再退出全屏，窗口恢复原位置且不消失", "窗口演示"),
            new("修复分支", "窗口", "托盘恢复置前", "最小化到托盘后从托盘恢复，窗口能到最前面", "窗口演示"),
            new("修复分支", "窗口", "关闭确认取消", "主窗口关闭时取消确认，之后最大化不盖住任务栏", "主窗口"),
            new("修复分支", "输入", "PinBox 二次加载", "离开文本输入页再回来，PinBox 仍能输入", "文本输入"),
            new("修复分支", "反馈", "Growl 确认只执行一次", "快速双击 Growl 的确认按钮，回调只执行一次", "消息通知"),
            new("修复分支", "启动", "主题文件损坏", "把 theme.txt 改成无效内容后启动，回退浅色主题不崩溃", "启动"),
            new("修复分支", "选择", "SearchComboBox 选中项颜色", "选中项在主色背景上文字清晰", "选择器"),
            new("修复分支", "进度", "加载动画隐藏后停止", "折叠 LoadingCircle / LoadingLine 后 CPU 回落", "进度加载"),
            new("修复分支", "窗口", "截图内存", "连续截图 5 次，进程内存不持续上涨", "窗口演示"),
            new("修复分支", "反馈", "Notification 回收", "弹出并关闭多条 Notification，关闭后不再闪动", "消息通知"),
            new("修复分支", "导航", "Drawer 反复开合", "反复开合抽屉 20 次，动画不变慢", "导航"),
            new("修复分支", "导航", "Ribbon 切换页面", "多次进出导航页后 Ribbon 交互正常", "导航"),
            new("修复分支", "交互", "EventToCommand", "交互页命令按钮的可用状态随 CanExecute 变化", "行为与命令"),

            // ── 第一批 ──
            new("第一批", "选择", "SearchComboBox 搜索不影响其他列表", "在本页样例里搜索，右侧列表保持全部 12 项", "本页"),
            new("第一批", "选择", "SearchComboBox 防抖", "连续输入时不卡顿，停顿约 0.3 秒后才过滤", "本页 / 选择器"),
            new("第一批", "选择", "SearchComboBox 关闭清空", "关闭下拉后再打开，搜索框为空、显示全部项", "本页 / 选择器"),
            new("第一批", "窗口", "截图事件不重复", "多次进出窗口演示页后截一次图，结果只提示一次", "窗口演示"),
            new("第一批", "动画", "无限动画不可见时停止", "取消勾选本页“显示动画样例”，任务管理器里 CPU 回落", "本页"),
            new("第一批", "状态", "Badge Processing", "ShowBadge 切换为 False 再 True，扩散动画能恢复", "状态标记"),
            new("第一批", "导航", "侧边栏命令", "侧边栏菜单项可用状态正常，切换页面不报错", "主窗口"),
            new("第一批", "主题", "阴影显示", "下拉框、菜单、提示的阴影与改动前一致", "选择器"),
            new("第一批", "数据", "DataGrid 选中无延迟", "点击表格行立即高亮，不再先闪底色", "数据展示"),
            new("第一批", "数据", "PropertyGrid 排序图标", "深浅主题下排序按钮图标都清晰，选中时颜色跟随按钮", "数据展示"),
            new("第一批", "导航", "TabControl 表头背景", "Plus 风格 Tab 的表头空白处不再是深色条", "导航"),
            new("第一批", "状态", "工控状态胶囊", "本页 7 种状态胶囊在深浅主题下都清晰", "本页"),
            new("第一批", "工程", "统一 XAML 命名空间", "本页用 https://powerfocus.com.cn/pf/ui 写法引用控件，能正常显示", "本页"),
            new("第一批", "工程", "net8 / net10 双目标", "分别以 net8.0-windows 和 net10.0-windows 启动演示程序，逐项走一遍本清单", "全部"),
            new("第一批", "主题", "深浅主题切换", "深浅主题各切一次，本清单涉及的页面无报错、无颜色穿帮", "全部"),

            // ── 第二批：性能 ──
            new("第二批", "图标", "PackIcon 显示", "图标页、侧边栏、按钮里的图标与改动前一致；设了背景或边框的 PackIcon 仍显示背景和边框", "图标"),
            new("第二批", "图标", "启动不再预热图标", "启动后任务管理器里 CPU 不再有几秒的高峰，首次打开图标页可能稍慢", "启动 / 图标"),
            new("第二批", "数据", "DataGrid 选中样式", "整行、单元格、单元格或行头三种选择方式下，选中颜色与改动前一致", "数据展示"),
            new("第二批", "数据", "DataGrid 行涟漪默认关闭", "点击表格行不再有水波纹；设 pf:DataGridAttach.IsRowRippleEnabled=True 后恢复", "数据展示"),
            new("第二批", "数据", "大表格滚动", "上千行的表格上下拖动滚动条不卡顿", "数据展示"),
            new("第二批", "数据", "PropertyGrid 虚拟化", "分组和不分组两种模式下滚动正常、编辑器显示正确、改值能写回对象", "数据展示"),
            new("第二批", "日期", "DateTimePicker 延迟创建", "首次打开下拉日历正常，选中日期与时间能回填，再打开显示上次的值", "日期时间"),
            new("第二批", "日期", "DateTimeSelector 延迟创建", "开始、结束两个日历首次打开都正常，快捷选项（今天、本周等）能正确回填", "日期时间"),
            new("第二批", "导航", "TabControl 拖动动画", "Plus 风格 Tab 默认没有表头移动动画；设 IsAnimationEnabled=True 后有，拖动排序正常", "导航"),
            new("第二批", "图片", "ImageViewer 解码缓存", "大图模式反复切换几张大图，内存不持续上涨；调用 ImageViewer.ClearDecodeCache() 后内存回落", "图片"),
            new("第二批", "反馈", "Growl 窗口关闭", "在子窗口里弹一条常驻 Growl 后关闭子窗口，再在主窗口弹 Growl 能正常显示", "消息通知"),

            // ── 第三批：主题与外观 ──
            new("第三批", "主题", "主题切换只换色板", "连续切换深浅主题 10 次，每次立即完成、无闪烁；逐页看渐变画刷、弹出层（下拉、菜单、提示）颜色都跟着变", "全部"),
            new("第三批", "主题", "日期控件跟随主题", "DateTimePicker、DateTimeSelector、带列表的日历时钟在切换主题后颜色正确（原先有 StaticResource 不跟着变）", "日期时间"),
            new("第三批", "主题", "跟随系统", "ThemeManager.ApplyTheme(ThemeMode.System) 后在 Windows 设置里切换深浅色，程序跟着变", "启动"),
            new("第三批", "焦点", "键盘焦点描边", "用 Tab 键在按钮、复选框、Tab 页、日历之间切换，焦点处有清晰的 2 px 描边；鼠标点击不出现", "按钮"),
            new("第三批", "窗口", "Win11 圆角与深色标题栏", "Win11 上窗口四角为系统圆角；深色主题下 Alt+空格 弹出的系统菜单是深色，切主题后跟着变", "主窗口"),
            new("第三批", "窗口", "右下角拖拽点", "可调整大小的窗口右下角拖拽点在深浅主题下都看得见", "窗口演示"),
            new("第三批", "外观", "深色底色", "深色主题下底色是深灰 #181A1D，区域逐级提亮，各页面没有看不清的文字或边框", "全部"),
            new("第三批", "外观", "按钮状态层", "默认和五种彩色按钮：纯色底，悬停 / 按下时叠一层浅色、文字不变淡；主色按钮深绿底白字；禁用时底色和文字变弱", "按钮"),
            new("第三批", "外观", "文本框聚焦", "点进文本框时底部 2 px 主色线从中间展开，离开时收回；带标题的文本框同样", "文本输入"),
            new("第三批", "外观", "DataGrid 新外观", "行高 36，选中行主色浅底 + 左侧主色条，表头有底色和底边线，滚动条一直显示；单元格选择、可编辑表格、Small 尺寸都正常", "数据展示"),
            new("第三批", "外观", "PropertyGrid 新外观", "分组仍有边框且能折叠；属性行悬停高亮，属性名颜色较淡；编辑器正常", "数据展示"),
            new("第三批", "外观", "Tab 下划线", "选中 Tab 的下划线是纯主色", "导航"),

            // ── 第四批：删除与统一版本（3.0）──
            new("第四批", "日期", "日历时钟合并", "DateTimePicker（表盘）与 DateTimeSelector（列表）打开、选日期时间、确认回填都正常", "日期时间"),
            new("第四批", "窗口", "窗口演示页", "窗口演示页没有 PopupWindow 和托盘两节，pf:Window、特效窗口、截图正常", "窗口演示"),
            new("第四批", "颜色", "Material 调色板", "颜色页的 19 套色板仍能显示（调色板已移到演示程序）", "颜色"),
            new("第四批", "工程", "三包统一版本与精确依赖", "打包后三个 nupkg 都是 3.0.0，Resources 与 Controls 的依赖写成 [3.0.0]", "打包"),
            new("第四批", "工程", "下游搜索", "升级前在下游搜 README“从 2.x 升级到 3.0”列出的名字，确认都没有引用", "下游"),
            new("清理", "工程", "移植残留清理后", "颜色选择器（HsbExtensions）、截图（MouseHook）正常；附加属性页 EdgeElement 一节左侧内容生效；列表、时钟列表模板正常；框架用本地包编译通过（ConfigHelper）", "下游"),
            new("清理", "演示", "样式变体页第 7 节", "枚举下拉框两种写法都有选项且隐藏项不出现；四个输入框填错会显示红框和错误文字；IP 判断按钮给出类别；PropertyGrid 里上次标定日期只弹日期、每日自检时间只弹时间，改完值能保存", "B 档"),

            // ── 设计审核 5.1（并入 3.0.0）──
            new("设计 5.1", "颜色", "状态色纯色", "主色、危险、警告、信息、成功按钮和标签都是纯色，没有左右深浅渐变；分页选中页码、按钮组选中项是深一档主色配白字", "浅色 / 深色"),
            new("设计 5.1", "输入", "悬停边框", "鼠标移到文本框、下拉框、日期框、数字框上，边框比平时更深（深色主题下更亮），而不是变淡", "浅色 / 深色"),
            new("设计 5.1", "文字", "状态色文字", "样式变体页第 5 节的彩色文字、输入框校验错误、必填星号清楚可读，深色主题下红色、蓝色、绿色文字不发暗", "浅色 / 深色"),
            new("设计 5.1", "动效", "切页与校验提示", "切换演示页、校验错误提示出现明显变快（约 0.25 秒）；在 Windows 设置里关掉“动画效果”后切页没有滑入动画，抽屉、对话框直接出现", "Windows 设置"),
            new("设计 5.1", "窗口", "标题栏按钮", "最小化、最大化按钮悬停是淡灰叠层，不再是大黑块；关闭按钮悬停为红底白字", "浅色 / 深色"),

            // ── 补齐演示 ──
            new("补演示", "附加属性", "附加属性实际效果", "附加属性页第 6 节每个样例都有效果：滚轮切换、下拉同宽、左侧内容、多选、流动动画、密码绑定、自动提示、开关文字等", "附加属性一览"),
            new("补演示", "日期", "列表模式日历时钟", "时间日历页第 5 节右侧 ClockMode=List 的日历能选时间并确认", "时间日历"),
            new("补演示", "反馈", "工控状态胶囊", "状态标记页第 5 节七种 StatusCapsule 颜色正确，切换深色后仍清楚", "状态标记"),
            new("补演示", "图标", "PackIcon 三种用法", "PackIcon 页顶部：图标元素、按钮里的 {pf:PackIcon} 标记扩展、Path 取 Geometry 三种都显示", "PackIcon"),
            new("补演示", "窗口", "Win11 窗口与 Sprite", "窗口演示页的直角、Mica、Snap Layout、跟随系统主题按钮可用；显示 / 关闭 Sprite 在屏幕右上角正常", "窗口演示"),
            new("补演示", "数据", "自定义属性编辑器与行水波纹", "PropertyGrid 的“亮度”用滑块编辑；勾选后 DataGrid 点击行有水波纹", "数据控件"),
            new("补演示", "图像", "大图解码缓存", "图片浏览器大图模式打开大图后点“清空解码缓存”，状态栏显示释放的大小", "图片浏览器"),
            new("补演示", "导航", "pf:TabControl 增强标签页", "导航控件页第 4 节：关闭按钮、右键菜单、拖动排序、中键关闭、溢出菜单都能用；关闭后计数同步减少；勾选各选项能即时切换", "导航控件"),
            new("补演示", "样式", "样式变体页能打开", "概览 > 样式变体：6 节都能显示，没有空白或报错；切到深色主题再看一遍颜色", "样式变体"),
            new("补演示", "样式", "紧凑尺寸 .Small", "样式变体页第 2 节：各 .Small 控件高度一致、比默认矮一档，下拉和日期弹窗正常", "样式变体"),
            new("修复", "按钮", "按钮文字不被裁掉", "样式变体页第 6 节：高度 22、字号 18、窄宽度的按钮、开关按钮、长按按钮、分裂按钮文字完整；默认尺寸按钮外观不变", "样式变体"),
            new("启动屏", "窗口", "启动屏半透明模式", "启动屏演示页第 5 节“半透明”：Win11 22H2 起是系统亚克力（圆角、阴影），Win10 是系统模糊（方角）；文字看得清，浓度滑块有效", "启动屏"),
            new("启动屏", "窗口", "启动屏其余模式", "系统实底：系统圆角和阴影、没有透明黑边；自绘卡片：圆角、柔和投影、细噪点和顶部高光描边，边缘不生硬；扫描条和波浪动画流畅", "启动屏"),
            new("启动屏", "窗口", "半透明自动回退", "Windows 设置关闭“透明效果”或远程桌面连接时，自动模式下启动屏和半透明窗口都变成实底，没有黑块", "启动屏"),
            new("启动屏", "窗口", "半透明窗口", "窗口演示页：半透明 Acrylic / Mica 两个示例窗口和“主窗口半透明”开关有效，切换深浅色主题后着色跟着变，拖动窗口不卡", "窗口演示"),
            new("启动屏", "主题", "启动屏状态文字颜色", "浅色和深色主题下分步初始化的状态文字都看得清，成功绿色、失败红色；基础启动屏初始文字不是绿色", "启动屏"),
            new("补演示", "样式", "补遗属性", "样式变体页第 6 节：FlexPanel 顺序为 B、C、A，红块居中在蓝块上，瀑布流随窗口宽度变列数，分页两侧页码数量不同，表格第三次点表头取消排序", "样式变体"),
        };

        public ObservableCollection<string> SharedCities { get; } = new();

        private bool _showAnimations = true;
        /// <summary>控制本页动画样例是否可见，用于确认不可见时动画停止</summary>
        public bool ShowAnimations
        {
            get => _showAnimations;
            set => SetProperty(ref _showAnimations, value);
        }

        public string Summary => $"已点检 {Items.Count(i => i.IsChecked)} / {Items.Count}";

        private void Item_PropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(RegressionCheckItem.IsChecked))
                RaisePropertyChanged(nameof(Summary));
        }
    }

    public class RegressionCheckItem : BindableBase
    {
        public RegressionCheckItem(string batch, string area, string title, string howTo, string page)
        {
            Batch = batch;
            Area = area;
            Title = title;
            HowTo = howTo;
            Page = page;
        }

        /// <summary>改动来自哪一批</summary>
        public string Batch { get; }

        public string Area { get; }

        public string Title { get; }

        /// <summary>怎么点检、看到什么算通过</summary>
        public string HowTo { get; }

        /// <summary>在哪个演示页点检</summary>
        public string Page { get; }

        private bool _isChecked;
        public bool IsChecked
        {
            get => _isChecked;
            set => SetProperty(ref _isChecked, value);
        }
    }
}
