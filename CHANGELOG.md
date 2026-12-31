# 更新记录

3.0 起 PF.UI.Shared、PF.UI.Controls、PF.UI.Resources 使用同一版本号。最近两个版本的说明随 NuGet 包一起发布（各项目 csproj 的 PackageReleaseNotes），更早的在这里。

## PF.UI.Resources

### 3.3.0 — 支持品牌主色与界面密度，样式修复与键盘操作补全
[升级须知]
- 自己整份复制过色板的，要补上新键：FloatingBorderColor、PrimaryFillTextColor / PrimaryFillTextBrush、EmbossShadowSoftBrush、EmbossShadowFadeBrush。
- RadioButtonBaseStyle 默认改为撑满所在位置；直接用这个样式又没写 HorizontalAlignment 的，点击范围会变宽。默认的单选按钮不受影响。
[新增]
- 尺寸键（随 ThemeManager.ApplyDensity 变化）：ControlPadding、TableRowHeight、TableHeaderHeight、IndicatorSize、RadioIndicatorSize、SwitchHeight、InputIconSize 等，内置样式改为用 DynamicResource 引用。
- PrimaryFillTextBrush：直接压在 PrimaryBrush 上的文字用它，换品牌主色后仍看得清。
[外观变更]
- 深色扁平风格下，弹出层的边线调亮。
- ListBox、ListView、TreeView 去掉选中时的延迟遮罩，选中立即变色。
- 扁平风格：列表选中色 ItemActiveVividBrush 由 #02AD8B 加深为 #01856A，白字更清楚。
- 与按钮同款的单选按钮：选中框由 4 px 深色改为内缩的 1 px 细线，颜色跟随文字。
- 不可用的密码框变淡，与其他输入框一致。
- 扁平风格下，SideMenuAccordion 也用整行底色加左色条的指示。
[修复]
- 图标切换按钮只设一个图标时，选中后图标不再消失。
- 日期、时间、日期时间选择框校验出错时显示红色边框。
- 环形、波浪进度条的百分比按 Minimum 和 Maximum 计算，例如 50 / 200 显示 25%，原来显示 50%。
- 输入框的清除按钮在键盘进入时也显示；没有内容或只读时隐藏。
- ComboBox、AutoCompleteTextBox 用键盘上下移动时高亮当前项；多选、搜索下拉项和单选按钮补上键盘焦点框。
- SearchBar 的搜索按钮不再占用 Tab 顺序。
- 内容延伸到标题栏的窗口最大化后，边缘不再被屏幕裁掉。
- 水波纹按控件圆角裁剪（列表、树、Shield 等）。
[启动屏 Splash]
- LoadingAction 抛出异常时不再直接结束程序：启动屏正常关闭，ShowDialog 返回 false，原因见新增的 LoadingException 属性。
- 用 Show() 打开、或开在自己的线程上时，加载完能正常关闭。
- 显示期间切换主题，半透明底色会跟着变。
[性能]
- 列表、表格行、卡片的投影改用现成的半透明画刷，不再逐项叠加透明度。
[其他]
- README 增加"画刷怎么选"；包内附带 XML 注释文档。

### 3.2.0 — 新增扁平风格色板和侧边菜单样式，四份色板重新配色
[行为变更 — 颜色，画刷键名不变]
- 浅色微浮雕：窗口底色 #BEC8B8 → #D7DDD2，卡片 #E7ECE3 → #EFF2EB，边框 #8F9D88 → #B0BBB0；深色微浮雕：去掉绿灰偏色，选中项改为更暗的翡翠色。
- 扁平风格：浅色为暖青纸色（画布 #E8ECE3、卡片 #F5F7F2），深色为炭黑（#111214、#181A1C），不是 2.x 的纯白 / 纯黑。
- 状态色降低饱和度：成功 #128246，警告 #DC9200（深色 #E09A00），危险 #D42D3B（深色 #D62E3D），信息 #1D70BF（深色 #1975C9）。
[新增]
- 色板 Colors/FlatDefault.xaml（浅色）、Colors/FlatDark.xaml（深色），由 ThemeManager.ApplyStyle(UIStyle.Flat) 选用，画刷键与原来两份一致。
- 扁平侧边菜单的选中底色和左侧色条同样滑动切换（pf:SlidingIndicator.IsAnimated=False 关闭）。
- 侧边菜单默认不再放点击涟漪（选中底块滑动已是反馈）；要恢复，在菜单项样式里设 pf:RippleAssist.IsRippleEnabled=True。
- 样式 SideMenuFlat：固定扁平外观的侧边菜单。SideMenu 默认样式和 SideMenuAccordion 随界面风格自动切换。
- Shield 的受光层在扁平风格下不显示。
[修复 — DataGrid]
- 编辑单元格时输入框四周留白过多，窄列里内容显示不全；现在输入框占满单元格，文字位置与非编辑时一致。
[外观变更 — 列表、树、下拉项，仅微浮雕风格]
- ListBox / ListView 的每一项是圆角卡片；TreeView 节点、ComboBox / AutoCompleteTextBox / SearchComboBox 选项选中时为凸起块，与表格选中行一致。选中项文字改用正文色（原先是白字）：项模板里按选中状态自己写死白字的要改掉。
- ListView 表头、Expander、GroupBox、PropertyGrid 分组标题与表格表头同一渐变；菜单与多选下拉的悬停底色跟着统一。
- 扁平风格取值不变；仅 AutoCompleteTextBox 选项由直角改为跟随控件圆角。
- 色板新增 ItemBrush、ItemStrokeBrush、ItemHoverBrush、PopupItemHoverBrush、ItemActiveBrush、ItemActiveVividBrush、ItemActiveTextBrush、ItemActiveStrokeBrush、ItemBarBrush、ListHeaderBrush。
[外观变更 — Card]
- 微浮雕：底部投影、顶缘高光（不再盖住上边框）；Header 为与表格表头同一渐变的凸起条并向内容区投影，Footer 为略凹的底栏。透明底或无边框的卡片不画立体效果。扁平不变。
- 纯文字的 Header / Footer 自动补内边距，Header 加粗；用模板或自带布局的不受影响。色板新增 CardFooterBrush。
[外观变更 — 按钮与输入框，仅微浮雕风格]
- 默认按钮改为凸起的渐变底，按钮、切换按钮、按钮式单选、连发、分裂、进度、加载中按钮加下缘投影；按下、选中、禁用、透明底或（Button）无边框时不画投影。
- 实心彩色按钮叠加上亮下暗的明暗层和上下边线（ButtonReliefStyle），按下、选中时换成顶部内阴影；只对不透明的纯色底生效。
- 图标切换、图标单选、按钮组、分页、胶囊选项卡同样处理：未选中凸起，选中凹陷；带关闭按钮的选项卡选中页为渐变底加顶边主色线（TabActiveBrush / TabLineBrush）。
- 下拉框、多选下拉框、搜索下拉框、自动完成的每个下拉项改为单独凸起（PopupItemBrush），项之间留 2 px 间隙；扁平风格只多了间隙。
- 滑块、区间滑块、预览滑块和进度条的轨道改为浅凹槽（SliderTrackBrush / SliderTrackVerticalBrush / ProgressTrackBrush），滑块圆钮凸起；扁平风格不变。
- 进度条高度小于 14 时不再显示百分比文字（原来会压在细条上看不清）。
- 时钟选中的小时由红色改为主题色；角标默认底色加深、文字改浅色，直接设 Background 时也看得清。
- 角标的文字颜色不再传给被包住的内容（原来彩色角标里的普通文字会跟着变成白色）。自定义角标文字颜色改设 pf:TitleElement.Foreground，直接设 Foreground 只影响内容。
- 默认单选按钮由固定的蓝色渐变改为跟随主题：未选为凹面、选中为主题色；评分的空星加深一档。
- 选项卡内容区、属性表外框、图标单选改为 4 px 圆角（两种风格都生效）；要直角设 pf:BorderElement.CornerRadius="0"。
- 文本框、下拉框、数字框、日期时间框等输入控件顶部加一道内阴影，略微内凹。扁平风格保持纯色。色板新增 ButtonBrush、ButtonHoverBrush、InputBrush。
[修复]
- 列表时钟（日期时间弹层的时、分、秒列）恢复为密排滚轮，不再套用列表的卡片式行。
- BorderTip* 底色改用与 Label 一致的 *TintBrush，浅色下不再发白、深色下不再过艳。
- ToggleButtonLoading* 彩色按钮改用 On*Brush 前景色，原来是深色字看不清；主色底改为 DarkPrimaryBrush。
- ComboBoxCapsule 选中项与按钮组统一为深主色底白字；CalendarWithListClock 标题栏与 CalendarWithClock 统一。
- ContextMenuButton、ContextMenuToggleButton 补上隐式样式，不再显示系统默认外观。
[外观变更 — DataGrid，仅微浮雕风格]
- 表头改为渐变加顶缘高光；每行是独立的圆角卡片，行间留约 5 px 间隙（行高仍为 40，另加 2 px 间距；Small 不加）；悬停、选中换底色，选中加左侧短色条。
- HorizontalGridLinesBrush 默认值在微浮雕下为透明（卡片之间不需要横线）；程序显式设置的仍按程序的画。
- 整行选中且表格失去焦点时，单元格不再各盖一层底色。
- 色板新增 TableHeaderBrush、RowBrush、RowStrokeBrush、RowGridLineBrush、RowHoverBrush、RowActiveBrush、RowActiveStrokeBrush、RowBarBrush，扁平风格下为原来的纯色。

### 3.1.0 — 浅色主题降低亮度，深色主题拉开层次
[行为变更] 浅色色板：由近白改为淡橄榄绿：窗口底色 #F3F4F6 → #BEC8B8、页面底色 BackgroundBrush #FFFFFF → #C6CFC1、面板 RegionBrush #F7F7F7 → #E1E7DC，
  SecondaryRegion / ThirdlyRegion / Surface1～3 同步调整，边框 BorderBrush 改为 #8F9D88，次要文字和状态文字同步加深以保证对比度；画刷键名不变。
  深色色板：底色 #181A1D → #131517，面板 #202326 → #1E2124，次级 #282B2F → #292D31，三级 #313439 → #353A40，边框 #3A3D42 → #565D65。
[新增] SkeletonPanel 样式支持 ShowDelay。
  新增画刷 MenuCardBrush / MenuActiveBrush（当前分组）/ MenuItemActiveBrush（二级当前页，同色系更深）/ EmbossHighlightBrush / EmbossShadowBrush。
[行为变更] SideMenu 默认样式：分组标题改为微立体卡片（渐变、描边、顶缘高光、底部投影，不用 Effect），悬停抬起，当前页所在分组加深；
  自带展开箭头；选中项底块滑动切换；分组行高 48 → 52，二级的图标和文字向右缩进 14。自己复制过分组头模板的项目仍是原来的外观，删掉自己的模板即可用新样式。
[行为变更] DataGrid 默认行高 36 → 40（DataGrid.Small 仍为 28）；自己写了 RowHeight 的表格不变。
[修复] 窗口最大化后边框看不见、最外圈约 7 px 内容被屏幕边缘裁掉。自己复制过 WindowWin10Template 的项目要在 WindowRoot 外面套一层面板，再给 WindowRoot 加 Margin="{TemplateBinding MaximizedInset}"（最外层元素的 Margin 会被 WindowChrome 清零）。
[修复] Win11 下窗口没有最大化时，四角的边框线被系统圆角切断。
[变更] Shield 加上下明暗的微立体效果，圆角 3 → 4。
[修复] Shield 浅色主题下左右两段文字是黑字压在深色底上，改为白字。
[性能]
- ComboBox（含 Extend / Plus / 表格编辑下拉）与 AutoCompleteTextBox 的下拉列表启用虚拟化，1000 项打开约 2.5～3.5 秒降到 0.4 秒以内。
  [行为变更] 下拉宽度按当前看得见的项计算，滚动到更长的文字时会变宽；要固定宽度设 pf:DropDownElement.ConsistentWidth=True。
  代码里用 ItemContainerGenerator 取下拉项容器的，屏幕外的项会取到 null；需要全部生成时设 VirtualizingPanel.IsVirtualizing=False。
- ListBox / ListView / TreeView 滚动时重用已有的项（Recycling）。
- 下拉框、菜单、右键菜单、ToolTip 的阴影移到内容背后单独画：没有显卡加速（远程桌面、弱显卡）时，下拉列表滚动的 CPU 开销约少四分之一；有显卡加速时无明显差别，外观不变。
  右键菜单、ToolTip 自己设了半透明背景的，底色会比以前深一点。
- [行为变更] DataGrid 的单元格、行、文本列不再各自设置字体，改为继承：在 DataGrid 上设 FontFamily，单元格会一起变。

### 3.0.0 — 主版本：删除无人使用的控件与资源，三包统一版本号，同时提供 net8.0-windows 与 net10.0-windows 两套程序集
[PF.UI.Controls、PF.UI.Resources、PF.UI.Shared 统一为 3.0.0，包之间精确依赖，必须一起升级]
[说明] Controls 1.2.2～1.4.0、Resources 2.2.2～2.4.0、Shared 1.1.1～1.2.0 是分批开发时的版本号，
  没有单独发布，下面各段的改动都包含在 3.0.0 里。
[DateTimeSelector 3.0 第 3 步]
- 新增 DateTimeSelectorShiftTemplate、DateTimeSelectorTouchTemplate，以及 WheelPicker / DateTimeWheel / ShiftRangePicker 的样式
  （WheelPickerBaseStyle、DateTimeWheelBaseStyle、ShiftRangePickerBaseStyle）。
- 新增 9 条中英文字符串：Lang.AllDay、Lang.ShiftsNotConfigured、Lang.Next、Lang.Year、Lang.Month、Lang.Day、Lang.Hour、Lang.Minute、Lang.Second。
[DateTimeSelector 3.0 第 2 步：默认 Split 换新外观]
- DateTimeSelectorBaseStyle（竖排）/ DateTimeSelectorCardStyle（卡片）/ DateTimeSelectorCardHorizontalStyle（横排卡片）
  结构不变、外观换新：36 px 逐段键入框、单月日历 + 时分秒列表弹层、快捷区间胶囊、开关代替勾选框，高度约多 20 px。
- 2.x 原样留作 DateTimeSelectorLegacyStyle / DateTimeSelectorLegacyCardStyle / DateTimeSelectorLegacyCardHorizontalStyle，
  修了其中勾选框不写回 IsChecked、打开日历时快捷单选被清空两处。
- 默认样式去掉 Margin="8,0"。
[DateTimeSelector 3.0 第 1 步]
- 新增 Mode=Range 一体化区间框模板 DateTimeSelectorRangeTemplate、Mode=Compact 紧凑胶囊模板 DateTimeSelectorCompactTemplate，
  由 DateTimeSelectorBaseStyle 按 Mode 切换；新增 DateTimeSegmentBox、RangeCalendar 的样式
  （DateTimeSegmentBoxBaseStyle / DateTimeSegmentBoxPlainStyle / RangeCalendarBaseStyle）。
- 新增 17 条中英文字符串：Lang.Yesterday、Lang.Last3Months、Lang.ThisMonth、Lang.PreviousMonth、Lang.CurrentShift、
  Lang.PreviousShift、Lang.Custom、Lang.QuickRange、Lang.Clear、Lang.Apply、Lang.SelectedDaysFormat、Lang.DaysFormat、
  Lang.HoursFormat、Lang.TimeRangeEndBeforeStart、Lang.TimeRangeOutOfRange、Lang.TimeRangeTooLong、Lang.PickEndDate。
[动画开关]
- 循环动画跟随 AnimationAssist：不确定进度条（默认、扁平、环形）、条纹进度条、波浪进度、Badge 扩散的触发器改为 MultiDataTrigger，
  多一个 AnimationAssist.State.IsEnabled 条件；关闭时不播放，运行中切换立即停 / 恢复。悬停变色等短过渡不改。
- 启动屏进度扫描条改由代码启动，关闭动画 / 远程桌面时不播放。
[展开折叠 / 切页 / 空状态]
- Expander 箭头不再换图形（UpGeometry / DownGeometry），改为同一个箭头转 180°；TreeView 箭头角度由触发器换变换改为 ExpandAnimation.ArrowAngle。
- 新增 FadeSlideUpTransition 故事板（淡入 + 上移 12 px，0.25 秒）。
- 浅色主题 FloatingTintColor / FloatingTintBrush 由 #D9F7F7F7 改为 #D9FFFFFF（Growl 材质底色、对话框雾面遮罩），与浮层白底一致。
[选中指示条]
- 默认 TabControl、TabControlInLine 模板加 TabIndicator 层；TabItemStyle 在所属 TabControl 的 pf:TabIndicator.IsActive 为 True 时不画自己的下划线。
  自定义 TabControl 模板没有这一层时，标签照旧自己画。
[骨架屏]
- 新增 SkeletonPanel 样式与两个预设占位模板 SkeletonTableTemplate（表头 + 6 行）、SkeletonCardTemplate（图标 + 标题 + 大数字 + 两行）。
[选中指示：侧边菜单 / 按钮组]
- SideMenu 默认模板与 SideMenuAccordion 加 SideMenuIndicator 层；菜单项样式在所属 SideMenu 的 pf:SlidingIndicator.IsActive 为 True 时选中项只留灰色轨道（手风琴为透明）。
- ButtonGroup 样式新增模板（原先是 ItemsControl 默认模板，Border + ItemsPresenter 不变），加 ButtonGroupIndicator 层；
  RadioGroupItem 选中时边框在所属 ButtonGroup 指示活动时保持普通颜色。ButtonGroupSolid 设 pf:SlidingIndicator.IsAnimated=False。
[Notification]
- Notification 样式默认 Padding 改为 12,6：不再贴着屏幕边缘，叠放的通知之间有间隔，内容的阴影不被窗口裁掉。
[删除（不兼容）]
- Chip、PopupWindow 的样式；NullableToVisibilityConverter、NullableToVisibilityReConverter、BrushRoundConverter 三个转换器键。
- 无人引用的图标与路径资源：05_Geometries.xaml 中 44 个几何键（保留 ConfigGeometry）、06_DrawingImages.xaml 全部 35 个、
  07_Paths.xaml 中 17 个路径样式（ClosePathStyle 保留，基样式设置已展开）。应用层图标请统一用 pf:PackIcon。
- 包里的 16 张演示图片（Images/PNG/1.png～11.png、DevOps-*.png）。
[外观（会改变下游外观，已在演示程序样板中确认）]
- 深色主题底色从纯黑改为深灰：Background #181A1D、Region #202326、SecondaryRegion #282B2F、ThirdlyRegion #313439，
  边框 #3A3D42 / #2C2F33。浅色主题不变。
- 按钮：ButtonDefault 与 Primary / Success / Info / Warning / Danger 改为纯色填充（新基样式 ButtonStateLayerBaseStyle），
  悬停、按下叠一层 8% 前景色，文字不再跟着变淡，禁用改用弱化的底色和文字色。主色按钮底色为 #01856A 配白字；
  警告按钮深色字，其余白字。ButtonIcon、ButtonDashed、ButtonCustom 等自带模板的样式不变。
- 输入控件焦点效果统一（PF.UI.Controls.FocusEffect）：文本框、密码框、下拉框（含可编辑、多选、搜索、自动完成）、数字框、
  日期 / 时间 / 日期时间选择器、搜索框、富文本框获得焦点或打开下拉时，默认底部 2 px 主色线从中间展开
  （文本框原先是整圈主色边框从中心缩放弹出，其余控件原先只是边框变主色、没有动画）。
  可选 pf:FocusEffect.Mode = Underline（默认）/ Border（整圈边框从中心放大，2.x 的效果）/ None，可继承，设在窗口上即整窗生效；
  带标题的模板只画在输入框上。pf:BorderElement.IsFocusAnimationEnabled="False" 仍为不播放动画、直接显示整圈主色边框。
  这些模板里聚焦 / 下拉打开时把 BorderBrush 设为 PrimaryBrush 的触发器（98 处）改为设置 pf:FocusEffect.IsActive。
- DataGrid 行点击水波纹（pf:DataGridAttach.IsRowRippleEnabled）恢复默认开启（2.3.0 起曾默认关闭）。
- 启动屏动效，五项各有开关（Splash 属性，默认全开；Windows 关闭“动画效果”时全部不播放）：
  EnableEntranceAnimation 入场（等窗口第一帧画出后再播，卡片 94% 放大淡入，LOGO、标题、副标题、版本号间隔 150 ms 依次上浮，状态栏随后淡入，共约 1.6 秒）；
  EnableLogoShine LOGO 扫光（每 3.5 秒一道斜向高光，用 LOGO 本身做遮罩，自定义 LogoSource 同样生效）；
  EnableAmbientGlow 背景流光（两团淡主色光斑缓慢漂移，BitmapCache，软件渲染时不显示）；
  EnableStatusTransition 状态过渡（状态文字新旧两行交叉淡入淡出，只有 6 px 轻微位移；Progress 变化时波浪进度平滑过渡）；
  EnableExitAnimation 退场（加载完成后约 0.3 秒淡出并缩到 97% 再设 DialogResult，最多等 1 秒；自绘卡片整窗淡出，系统窗口淡出内容）。
  动画只改透明度、位移、缩放。退场会让 ShowDialog 晚约 0.3 秒返回，不需要时设 EnableExitAnimation=false。
- 启动屏：暗色主题下自带 LOGO 改为亮绿色（#3BD9B6，形状不变），切换主题即时更新；亮色主题、以及项目自己设置的 LogoSource 原样显示。
- DataGrid：行高 44 → 36（Small 24 → 28，表头 20 → 30），去掉行间距改用底部分隔线；选中行改主色浅底 + 左侧 3 px 主色条、
  文字保持正文色；表头加表面色与底边线、文字用次要色加粗；滚动条常显 4 px；表格内用 Display 文字模式。
- DataGrid 网格线（默认仍不显示）：HorizontalGridLinesBrush / VerticalGridLinesBrush 默认改用 BorderBrush，随主题切换；
  原先是 WPF 默认的纯黑，浅色主题下很突兀。自己设过网格线颜色的不受影响。
- PropertyGrid：属性行整行悬停高亮，属性名用次要文字色，表内用 Display 文字模式；分组边框和折叠保持不变。
- TabControl：选中下划线由标题渐变改为纯主色。
[外观：设计审核 5.1（键名不变或只新增键）]
- PrimaryBrush、DangerBrush、WarningBrush、InfoBrush、SuccessBrush 由渐变改为纯色；TitleBrush 改为纯色深一档主色 #01856A
  （分页、按钮组选中底和日历标题底上是白字）。需要渐变的地方请自己定义。
- 新增 BorderStrongBrush（浅色 #878C94，深色 #6B7078，对底色约 3:1）：输入框、下拉框、复选框等 16 个样式的 69 处悬停边框
  由 SecondaryBorderBrush（比默认边框还淡）改为它；SecondaryBorderBrush 保留作分隔线。
- 新增文字用状态色 AccentTextBrush、WarningTextBrush、DangerTextBrush、InfoTextBrush、SuccessTextBrush（对卡片底色至少 4.5:1）：
  TextBlockDefaultPrimary / Accent / Danger / Warning / Info / Success、校验错误文字、标题上的必填星号、DataGrid 行校验“!”改用它们。
  状态色本身（DangerBrush 等）仍用于填充。
- 切页、校验提示等 TransitioningContentControl 动画 0.8 秒 → 0.25 秒；Windows 关闭“动画效果”时不播放，
  抽屉、对话框、通知等用 AnimationHelper 创建的动画时长变为 0（新增 AnimationHelper.IsAnimationEnabled / AdjustDuration）。
- 标题栏最小化、最大化按钮悬停由 50%/70% 黑色遮罩改为淡色叠层 TitleButtonHoverBrush；关闭按钮红色放进色板 CloseButtonHoverBrush。
[外观：设计审核 5.2（键名不变或只新增键；禁用态、按钮族、阴影只给浮层三项不做）]
- 表面色阶：pf:Window 与 Window 默认背景 SecondaryRegionBrush → Surface0Brush（浅色微灰画布 #F3F4F6）；Card 背景 RegionBrush → Surface1Brush（白卡片）。
  新增 FloatingSurfaceBrush（浅色 #FFFFFF，深色 #282B2F，比卡片亮一档）：ToolTip、ContextMenu、Poptip、DialogFrame、Growl，
  以及下拉框、多选下拉、搜索下拉、自动完成、子菜单、SplitButton、ToolBar 溢出、PropertyGrid 提示等 28 处弹出层改用它；
  弹出层里的项悬停由 SecondaryRegionBrush 改为 Surface3Brush（深色下原先与新浮层同色看不出来）。Region 系列键保留不变。
- 圆角三档：小档 DefaultCornerRadius 4，中档 CornerRadius.Medium 8，大档 CornerRadius.Large 由 10 改为 12。
  Card、ContextMenu（内边距 4）、Poptip、Growl 用中档；ToolTip 2 → 4、复选框 2 → 4。
- ToolTip 模板改为使用 Background（原先写死 RegionBrush，设 Background 不生效）。
- 焦点框：FocusVisualMargin0 / FocusVisualRadius0Margin0（列表项、页签、树节点、侧边菜单等 12 处）由 60% 透明灰色虚线
  改为 2 px FocusBrush 实线，贴着控件边缘向内画；RectangleFocusVisual 向外 2 px → 1 px；复选框焦点框同样改为实线。
- 深色主题文字降亮：PrimaryText #FFFFFF → #E6E7E8，SecondaryText #D0D0D0 → #B4B7BB。
- 滚动条：拇指平时 2 px → 4 px（悬停仍展开到 8 px），原生模板平时不透明度 0.3 → 0.5。
- Growl：灰底 ThirdlyRegionBrush → FloatingSurfaceBrush + 1 px 边框，左侧 3 px 状态色条（颜色同图标），圆角用中档。
- Empty：默认插图换成线形图标（PackIcon InboxOutline），说明文字改次要色、可换行；内容（下一步操作，如“刷新”按钮）
  显示在说明下方，没有内容时不占位。原插图键 EmptySimpleLogo / LogoRectangle4Empty 保留，可设 Logo 换回。
- 复选框：未勾选底色 White → Surface1Brush（深色主题下不再是白方框），勾选底色 PrimaryBrush → DarkPrimaryBrush，
  勾用 OnPrimaryBrush（与主色按钮一致，深色主题下不会变成白底白勾）。
[弹出层材质（PopupMaterial，默认关闭）]
- 新增 FloatingTintBrush、FloatingHighlightBrush、FloatingScrimBrush；Growl 模板在 pf:PopupMaterial.IsActive 为 True 时改用半透明底和细高光描边。
- 47 个模板里的 Popup 加上 pf:PopupMaterial.Attach，开关关闭时没有任何变化。
[修复]
- Button、ToggleButton、RepeatButton、RadioButton（按钮样式）、SplitButton、ProgressButton 的模板改用 ElasticPadding，
  设了较小 Height / Width 或较大字号时内边距自动收缩，文字不再被裁掉。
[启动屏 Splash（3.0）]
- 新增 WindowMode（SplashWindowMode，默认 Auto）与只读 ActualWindowMode，MaterialOpacity 默认 0.1：
  Translucent 半透明磨砂（Win11 22H2+ 系统亚克力，系统圆角和阴影；Win10 1809+ 系统模糊，方角）；
  SystemSolid 系统窗口 + 实底；MaterialCard 自绘圆角卡片（柔和投影 + 细噪点 + 主色微光 + 内高光描边，边框改为主题边框色）。
  新增 Wallpaper（仿 Mica）：系统窗口，背景读桌面壁纸自己画（PF.UI.Controls.WallpaperBackdrop），不依赖系统模糊，不会发黑。
  Auto 按系统版本选：Win10 一律 Wallpaper（工控机上系统模糊常常不出，且检测不到，失败时底色发黑）；
  Win11 22H2 起能用半透明就用 Translucent，否则（含 Win11 21H2、远程桌面、关闭透明效果、软件渲染）也用 Wallpaper。
  Translucent / SystemSolid 用带边框的窗口样式（标题栏由 WindowChrome 去掉）：系统只在有窗口边框的窗口上画材质和系统阴影；
  MaterialCard 是分层窗口，仍为无边框。
  模糊由系统合成器完成，不用 WPF BlurEffect。系统窗口模式下窗口尺寸为 788×448（卡片大小不变），MaterialCard 为 820×480；
  投影移到独立底层，扫描条和波浪动画不再触发投影每帧重算。
- 状态文字改用主题色：Info 用 PrimaryTextBrush（旧版写死白色，浅色主题下看不见），Success / Warning / Error / Fatal
  用 SuccessBrush / WarningBrush / DangerBrush / DarkDangerBrush。MessageType 默认值由 Success 改为 Info（旧版初始文字是绿色）。
  MessageTypeToBrushConverter 保留，同样改取主题色。
- 版本号胶囊与主色按钮一致：DarkPrimaryBrush 底 + OnPrimaryBrush 白字；副标题改用 SecondaryTextBrush。
### 2.4.0 — 主题切换只换色板（次版本），同时提供 net8.0-windows 与 net10.0-windows 两套程序集

[须与 PF.UI.Controls 1.4.0、PF.UI.Shared 1.2.0 一起升级]
[性能]
- 与主题相关的画刷从 Themes/Default.xaml（01_Brushes.xaml）移到色板字典 Colors/Default.xaml、Colors/Dark.xaml，
颜色写死并冻结（由 tools/generate-palette.py 生成）。切换主题只需替换色板（ThemeManager.ApplyTheme），
不必重载整个样式字典。下游 App.xaml 的两层写法照常可用。
- 日期控件（DateTimeSelector、CalendarWithListClock）里引用画刷的 StaticResource 改为 DynamicResource，主题切换后跟着变。
[新增]
- 色板新键：Surface0～3、On*（彩色填充上的前景）、*SolidBrush（纯色填充）、FocusBrush。原有键含义不变。
- pf:Window 模板：IsMaxButtonHovered 时最大化 / 还原按钮显示悬停色（Snap Layout 用）。
[修复]
- 键盘焦点描边改为 2 px 实线、颜色用 FocusBrush（原先是 60% 透明的灰色虚线，几乎看不见）；
Tab 页、日历按钮、自定义列表项、属性表下拉项、Ribbon 标签头原先关掉了焦点描边，现已打开。只在键盘操作时出现。
- 窗口右下角拖拽点改用 ThirdlyTextBrush（原先是写死的白蓝渐变）；DataGrid 校验提示改用 DangerBrush。

### 2.3.0 — 性能优化（次版本），同时提供 net8.0-windows 与 net10.0-windows 两套程序集

[须与 PF.UI.Controls 1.3.0、PF.UI.Shared 1.1.1 一起升级]
[性能]
- DataGrid：单元格样式不再逐格向上查找 DataGrid 和 DataGridRow（改用可继承附加属性和 TemplateBinding），
大表格滚动时绑定开销明显下降。
- DataGrid 行点击水波纹默认关闭（行为变化）：需要时设 pf:DataGridAttach.IsRowRippleEnabled="True"。
- PackIcon：默认模板去掉一层 Border 和重复的几何转换；没有背景和边框时用更精简的模板。
- PropertyGrid：属性列表始终开启虚拟化（原先分组时整列表一次性生成）。
- DateTimeSelector：模板里的两个日历改为占位容器，第一次打开时才创建。
- pf:TabControl：Plus 模板表头的移动动画跟随 IsAnimationEnabled（默认关闭），关闭时不再每帧计算布局。

### 2.2.2 — 修复与小清理（补丁版），同时提供 net8.0-windows 与 net10.0-windows 两套程序集

[须与 PF.UI.Controls 1.2.2、PF.UI.Shared 1.1.1 一起升级]
[性能]
- 看不见时不再空转的动画：Badge 的 Processing 状态（ShowBadge=False 或控件不可见时停止）、
ProgressBar 不确定状态与条纹样式、CircleProgressBar 不确定状态、WaveProgressBar。
- DataGrid 选中行：删除 380 ms 的延迟遮罩，选中立即高亮。
[修复]
- PropertyGrid 排序按钮图标改为矢量图标并跟随按钮前景色（原先写死颜色，深色主题下出戏）。
- pf:TabControl 的 Plus 模板表头背景误用文字画刷 SecondaryTextBrush，改为 SecondaryRegionBrush；
删除 TabControlBaseStyle 中不生效的 Foreground=White。
- SearchComboBox 选中项引用了不存在的画刷（来自 review/perf-bugfix）。
[清理]
- 01_Brushes.xaml 与 03_Effects.xaml 重复定义的 EffectShadowColor、EffectShadow1~5 只保留 03_Effects.xaml 一份。
- 资源字典内部的 pfcontrol / interactivity 前缀统一为 pf（只影响本库内部，下游不受影响）。
[新增]
- 圆角三档键：CornerRadius.Small（4）/ CornerRadius.Medium（8）/ CornerRadius.Large（10），DefaultCornerRadius 仍为 4。
- 工控状态胶囊样式：StatusCapsule.Run / Standby / Pause / Alarm / OK / NG / Offline（用于 Label）。
- 样式选择器加入统一 XAML 命名空间 https://powerfocus.com.cn/pf/ui。


### 2.2.1 — 重新发布，内容与 2.2.0 相同

- 与 PF.UI.Controls 1.2.1 配套，两包仍须一起升级。


### 2.2.0 — ImageViewer 新模板 + 多尺寸程序图标

[必须与 PF.UI.Controls 1.2.0 一起升级]
- ImageViewerBaseStyle：图片外包 Canvas（不再绑定 ImageWidth/ImageHeight/ImageMargin，
缩放平移由控件的矩阵变换完成），新增大图模式解码中的 LoadingCircle，导航小窗高质量缩放。
新控件配旧模板、旧控件配新模板都会显示异常。

[修复]
- Images/ICO/-pfico.ico（启动屏与主窗口图标）：原为单张 174x168 非正方形帧，任务栏只能硬缩放，
偶发模糊、变形或退回默认图标；改为 16~256 共 10 个方形尺寸。

[新增文案]
- Lang.ImageFileFilter（"{0} 图像|*{1}"，英文包同步）：ImageViewer 大图模式保存原图时的筛选器。


### 2.1.0 — 全局语言机制 + 图标按钮文字压图标修复

[新增：多语言]
- Themes/Basic/12_Strings.xaml：控件库全部 26 条用户可见文案抽为 Lang.* 资源键，
简体中文作为「地板」随 Default.xaml 一起发布。下游不做任何配置时文案照常显示，
不是破坏性变更。
- Languages/en-US.xaml：内置英文包（刻意放在 Themes/ 之外，避免被 XAMLTools
自动并入 Default.xaml）。
- 主题中 47 处硬编码中文改为 {DynamicResource Lang.*}，配合 PF.UI.Shared 的
LanguageManager 可运行时热切换；目标语言缺失的键自动回落到地板，不会空白。
下游可注册自有语言字典参与切换，详见 PF.UI.Shared v1.1.0 说明。

[修复]
- ButtonIcon / ButtonIconCircular：模板内 Path 与 ContentPresenter 在同一 Grid
单元重叠摆放，而 WPF 会给 DatePicker、Calendar 等控件的图标按钮运行时注入
「显示日历」「上一个按钮」之类辅助文本，原「Content 为 null 才隐藏」的触发器因此
失效，文字被裁切后压在图标上。规则改为「有图标就只显图标，无图标才回落显示
Content」，一次性覆盖 DatePicker / DateTimePicker / TimePicker 的 15 处按钮
与 Calendar 的上/下月按钮。若此前依赖该样式同时显示图标与文字，请改用
ButtonDefault 等常规按钮样式。
- FlowDocument 阅读器工具栏两处放大/缩小提示互换的错误。

### 2.0.0 (2026-07-30) — 全局字体机制 + 思源黑体拆分为独立包（破坏性变更）

[破坏性变更]
- 移除 7 个从未真正生效的字体键（原 URI 缺少 #FamilyName，一直静默回退系统字体，
全仓库/下游零引用）：Source_Han_Sans_SC_Bold / ExtraLight_ExtraLight / Heavy_Heavy /
Light_Light / Medium_Medium / Normal_Normal / Regular。
迁移方式：改用新的单一键 GlobalFontFamily 并通过 FontWeight 选字重：
  Source_Han_Sans_SC_ExtraLight_ExtraLight → FontWeight="250"
  Source_Han_Sans_SC_Light_Light           → FontWeight="Light"      (300)
  Source_Han_Sans_SC_Normal_Normal         → FontWeight="350"
  Source_Han_Sans_SC_Regular               → FontWeight="Normal"     (400)
  Source_Han_Sans_SC_Medium_Medium         → FontWeight="Medium"     (500)
  Source_Han_Sans_SC_Bold                  → FontWeight="Bold"      (700)
  Source_Han_Sans_SC_Heavy_Heavy            → FontWeight="Black"     (900)
  注意：思源黑体的 "Normal" 字重实际是 350，WPF 的 FontWeight="Normal" 对应 400
  （即思源的 Regular），需要 350 那一档必须显式写 FontWeight="350"。
- 7 个思源黑体 otf 文件（约 111MB）已整体移出本包，拆分为独立可选包
PF.UI.Fonts.SourceHan；本包体积大幅下降。不需要思源黑体的消费方无需任何改动。

[新功能]
- 新增全局字体键 GlobalFontFamily，默认回退系统字体（Microsoft YaHei UI /
Segoe UI），767 个内置样式已通过工具批量注入 FontFamily Setter，全局统一生效。
- 引用 PF.UI.Fonts.SourceHan 包（App.xaml 追加一个 MergedDictionaries 条目）即可
将全局字体覆盖为思源黑体 7 字重，不引用则保持系统字体，零配置。

### 1.1.1 (2026-07-03) — Splash 更改边框颜色


### 1.1.0 (2026-07-03) — Splash 重设计 + LogoSource/Progress 依赖属性

[新功能]
- Splash 新增 LogoSource 依赖属性（ImageSource），用法与 WelcomeText 一致，
消费项目可在 CreateShell 中通过 splash.LogoSource = ... 覆盖为自己的品牌 LOGO；
展示时 Stretch=Uniform，不会因外部图片长宽比例与默认图不同而变形。
- Splash 新增 Progress 依赖属性（double，0~100），绑定至新版状态栏的
WaveProgressBar.Value，消费项目可在 LoadingAction 执行过程中驱动真实加载进度。

[界面改版]
- Splash 由通栏大图旧版布局改为圆角卡片 + 投影 + 扫描进度条 + 状态栏的现代化设计
（820×480，AllowsTransparency，参照成熟范例重写）。
- 状态栏加载指示由 LoadingLine 改为 WaveProgressBar；WaveFill 使用
PrimaryColor→InfoColor→PrimaryColor 纵向三色渐变（纵向而非对角线，避免随
PART_Wave 内建的横向循环滚动动画产生周期性跳色）。
- 窗口显式清零 BorderBrush/BorderThickness，修复 AllowsTransparency 场景下
WindowWin10 样式默认窗体描边（PrimaryBrush 1px，按整窗尺寸绘制）与卡片自身
圆角描边不对齐、露出方形外框的问题。

### 1.0.0 - 初始版本

## PF.UI.Controls

### 3.3.0 — 修复与键盘、关闭动画时的表现补全
[升级须知 — 行为变更]
- Pagination.PageIndex 改为默认双向绑定：翻页会写回数据源。绑到只读属性的要写明 Mode=OneWay，否则会报绑定错误。
- SearchComboBox.IsSynchronizedWithCurrentItem 默认改为 False：绑定的值不在列表里时，不再一显示就选中第一项并写回数据源。需要跟随当前项的显式设 True。
- 动画关闭或远程桌面时不再播放水波纹，按钮按住时内容变淡。
- Window 最大化时不再改写 Padding，自己设的 Padding 保持不变（伸出屏幕的部分由 MaximizedInset 处理）。
- GlowWindow 默认套用 WindowGlow 样式，发光为主题色。
- DialogOverlay 还开着时再次 Show：前一次等待以空结果结束，原来会一直等下去。
[新增]
- ThemeTransition.Apply(颜色, 起点元素)：换品牌主色时播放圆形扩散动画。
- WallpaperBackdrop.Detach()：换成别的背景前停止跟随窗口和壁纸。
[修复 — 窗口]
- 程序还没创建过控件库窗口就先用到 DialogWindowStyle 等窗口样式，或先用到 ElementGroup 的样式时，不再抛 TypeInitializationException，之后的样式也能正常加载。
- GlowWindow 一显示发光就报错（引用了不存在的图片）；发光改由代码生成。
- 副屏在主屏上方或左侧时，拖 GlowWindow 边框不再抛溢出异常。
- 全屏、隐藏标题栏与最大化交替切换后，标题栏高度不再变成 0。
- 远程桌面连上或断开后，窗口材质会重新应用。
[修复 — 输入]
- DateTimePicker、TimePicker：值被程序设为空时，框里的文字同步清空。
- DateTimeSegmentBox：值为空时只是点进去再离开，不再写入默认日期；只读时也不再显示默认日期。
- SearchComboBox：搜索时已选中的项不再被取消并写回空值；DisplayMemberPath 支持 Dept.Name 这样的多级路径。
- CheckComboBox、SearchComboBox：关闭下拉时只释放自己的鼠标捕获。
- WheelPicker、ShiftRangePicker：程序跨天、跨年一直开着时，新打开的控件按当天日期计算范围。
[修复 — 弹出与通知]
- Drawer：所在页面被切走时遮罩一起移除；关闭时活动窗口已变也能正常关；再次打开时改过的内容、方向和遮罩会生效。
- DialogOverlay：关闭动画没播完又打开时，新内容不再被收起；重新套用模板不再抛异常。
- Growl：全部清除后，已清掉的通知不会再触发 ActionBeforeClose；桌面通知窗口被直接关掉后还能再弹；右键菜单"关闭全部"有文字了；桌面通知避开顶部任务栏。
[修复 — 数据与其他]
- SideMenu：移除别的菜单项时保留当前选中，不再出现两项同时高亮。
- PropertyGrid：SelectedObject 设为空时清空列表；搜索时名称为空的属性不再报错。
- DataGridAttach：小尺寸列样式会带上基样式里的设置和触发器；列上自己写的属性不会被基样式盖掉。
- NumberRoll：值为无穷大时不再抛异常。
- DeferredContent：某一块加载出错时，后面的继续加载。
- SlidingTabContainer：页面里的下拉框、列表换选中项时，不再误播切页动画。
- ImageViewer：图片尺寸无效时不再弹消息框。
- Skeleton：占位隐藏后停止光带动画，不再空转。
[其他]
- 包内附带 XML 注释文档。

### 3.2.0 — 新增界面风格切换（微浮雕 / 扁平）
[新增]
- ThemeTransition.Apply(UIStyle, origin)：切换界面风格并播放圆形扩散动画。
- SideMenuIndicator.IsFlat（附加属性，设在 SideMenu 上）：滑动指示改为整行直角底色加贴左色条。
- Card 新增只读属性 IsTextHeader、IsTextFooter。
[修复 — SideMenu]
- 运行中更换 ItemContainerStyle 或模板时，已展开的分组会收起、ShowOne 模式会丢掉选中页；现在展开和选中都保持不变。
- 更换 ItemContainerStyle 后，已展开分组里的菜单项点击无反应、分组展开动画消失（WPF 把取下再装回的项一直标成未加载）；现在按是否仍在窗口里判断。

### 3.1.0 — SkeletonPanel 新增 ShowDelay（骨架延迟出现，默认 0 = 与 3.0.0 相同）、EntryDelay（页面打开时先显示骨架的毫秒数，切页动画播完再生成内容，默认 0 = 不占位）与只读属性 IsPlaceholderVisible；加载期间内容不响应鼠标。
[SideMenu]
- 分组展开、收起改为高度 + 透明度动画（220 / 170 ms，可中途反向）；跟随 AnimationAssist，ExpandAnimation.IsEnabled=False 可单独关闭。
- SideMenuIndicator 新增 BlockFill / BlockStroke / BlockHighlight / BlockShadow：选中项的立体底块随选中滑动；不设时仍只画色条。
- SideMenuItem 新增只读属性 IsCurrent：分组下有子项被选中时为 True，分组收起后仍保持。
- 修复：ShowOne / Accordion 模式点第二组时第一组不收起（点击回写 SelectedItem 时把当前分组清掉了）。
[性能]
- PackIcon：图标数据改为内嵌二进制、用到哪个读哪个，首个图标约 56 ms 降到 4 ms，程序集小约 2.7 MB；公开成员不变，Prewarm 保留但不必再调用。
- DataGridAttach：增删列时只处理新加的列，列样式不再一层层套叠；行号只更新已生成的行。
  修复：ApplyDefaultStyle / ShowRowNumber 设为 False 后仍在处理（事件没有取消订阅），关闭行号时清掉已有行号。
  TextColumnStyle 等在运行中更换时，已有的列会按新样式重新叠加（以前要等下次增删列）。
- Window 弹出动画跟随 AnimationAssist：关闭动画或远程桌面时直接显示。
- ScrollViewer 平滑滚动、TabItem 拖动动画不再叠加旧动画；连续滚动时旧动画结束不会再改位置。
- AutoCompleteTextBox：上下键选择时，列表会滚到选中项。
- Window：新增只读属性 MaximizedInset（最大化时窗口伸出屏幕的宽度），默认模板按它缩进，最大化后边框和最外圈内容不再跑到屏幕外。
- Window：新增只读属性 FrameCornerRadius / InnerFrameCornerRadius（系统此刻裁的圆角半径），默认模板沿圆弧画边框，Win11 还原状态下四角的边线不再被切断。
- PopupMaterial：认得内容背后单独画阴影的 Border，开启材质时隐藏它；自己重写的旧模板不受影响。

### 3.0.0 — 主版本：删除无人使用的控件与资源，三包统一版本号，同时提供 net8.0-windows 与 net10.0-windows 两套程序集
[PF.UI.Controls、PF.UI.Resources、PF.UI.Shared 统一为 3.0.0，包之间精确依赖，必须一起升级]
[说明] Controls 1.2.2～1.4.0、Resources 2.2.2～2.4.0、Shared 1.1.1～1.2.0 是分批开发时的版本号，
  没有单独发布，下面各段的改动都包含在 3.0.0 里。
[DateTimeSelector 3.0 第 3 步：Shift + Touch]
- Mode=Shift：新控件 ShiftRangePicker（7 天日期条、班次按钮、时间轴，5 分钟一档，松手生效）；跨午夜的夜班算在开始那天。
- Mode=Touch：新控件 WheelPicker（滚轮，44 px 一行，惯性后吸附）、DateTimeWheel（年月日时分秒）；大字段 + 弹层“下一步 / 确定”。
- 新增 UseWheelPopup（Split 的弹层改用滚轮）、EditRange、IsEditingEnd、OpenDropDownCommand、NextFieldCommand；
  EffectiveShifts 改为只读依赖属性。
[DateTimeSelector 3.0 第 1 步：内核 + Range + Compact]
- 一个内核、多套外观：新增 Mode（Split 默认 / Range / Compact / Shift / Touch）。
  原有属性、事件、样式键和 PART_ 部件名全部保留。
- 修复：起止默认值停在程序启动那一刻（改为构造时取今天整天）；点“近一周 / 近一月”TimeRangeChanged 连发两次、
  第一次可能结束早于开始（改为一次写入只发一次）；看不出当前用的哪个快捷区间（新增 ActivePreset，旧单选跟着走）。
- 新增：Presets（9 个内置快捷区间，可增删）、ActivePreset、ApplyPreset / RefreshPreset、Shifts / DefaultShifts 班次
  （跨午夜的夜班算在开始那天）、MinDate / MaxDate / MaxSpan（默认不限）、HasError / ErrorText、ShowSeconds、
  FirstDayOfWeek（默认周一）、CommitMode（默认 Split/Shift 立即生效，Range/Compact/Touch 点“确定”才生效）、
  EditStartTime / EditEndTime、IsDropDownOpen；TimeRangeChangedEventArgs 增加 OldStartTime / OldEndTime / Preset / Source。
- 新控件 DateTimeSegmentBox（逐段键入日期时间）、RangeCalendar（双月区间日历，可跨月、悬停预览、月份格子跳转）。
[动画开关]
- LoadingCircle / LoadingLine / RunningBlock / AnimationPath 跟随 AnimationAssist：关闭（含远程桌面）时停住，开关恢复后继续；
  AnimationPath 停在路径完整画出的一帧。FocusEffect 经 AnimationHelper 一并跟随。
[展开折叠 / 切页 / 空状态]
- 新增 ExpandAnimation（附加属性）：Expander 四个方向、TreeView、PropertyGrid 分组展开时箭头 0.15 秒旋转、内容 0.2 秒淡入并滑入 4 px，
  折叠直接收起，不做高度伸缩。pf:ExpandAnimation.IsEnabled（可继承，默认 True）关闭；跟随 AnimationAssist；页面打开时已展开的不播放。
- TransitioningContentControl 支持新增的 TransitionMode.FadeSlideUp。
- Empty 出现时 0.2 秒淡入（DataGrid / ListView / ListBox / TreeView 设 pf:Empty.ShowEmpty=True 后数据为空时显示）。
- 弹出层材质（PopupMaterial）改按 FloatingSurfaceColor 着色（与浮层表面色一致），老主题没有这个资源时退回 RegionColor。
[选中指示条 / 数字滚动 / 依次入场]
- 新增 TabIndicator：默认 TabControl 与 TabControlInLine 模板里的共享选中线，切换标签时 0.25 秒滑到新标签并改变长度（标签在上下左右都支持），
  只影响绘制、不重新布局；窗口缩放、标签增删时直接对齐。pf:TabIndicator.IsAnimated（设在 TabControl 上，可继承，默认 True）为 False 时
  回到每个标签自己画下划线。pf:TabControl（Plus）、胶囊、滑块样式不变。
- 新增 NumberRoll（默认不用）：TextBlock 上 pf:NumberRoll.Value / Format（默认 N0）/ Duration（默认 0.4 秒），从当前显示值滚到新值。
- 新增 EntranceAnimation（默认关）：Panel 上 pf:EntranceAnimation.IsEnabled，第一次加载时前 MaxItems（12）个子元素每隔
  StaggerMilliseconds（30）毫秒淡入并上移 Offset（12）px，同一面板实例只播一次；EntranceAnimation.Replay(panel) 立即重播。
- 以上都跟随 AnimationAssist。
[骨架屏 / 对话框快照模糊 / 进度平滑 / 新增行淡入]
- 新增 Skeleton（Shape = Text / Rect / Circle，Lines、LineHeight、CornerRadius、Fill 默认 Surface3Brush）与 SkeletonPanel
  （IsLoading 时显示 Placeholder / PlaceholderTemplate，否则显示内容并 0.2 秒淡入）。光带全程序共用一支画刷、一个时钟（1.5 秒一圈），
  没有骨架显示时停止；pf:Skeleton.ShimmerEnabled（可继承）关闭光带；关闭动画 / 远程桌面时只画灰块。
- DialogOverlay 新增 BackdropMode（Default 原行为 / Frosted / Blur）与 BlurRadius（默认 24）：Blur 打开时把下面页面按 1/4 分辨率拍一张、
  模糊一次当背景（静止），关闭时释放；拍不到 HwndHost 里的内容。模糊与 WallpaperBackdrop 共用 BitmapBlur。
- 新增 pf:ProgressBarAttach.SmoothValue（默认 False）：值变化时显示值 0.25 秒走到新值，绑定的数据源不受影响；所有 RangeBase 可用。
- 新增 pf:DataGridAttach.FadeInNewRows、pf:ListBoxAttach.FadeInNewItems（默认 False）：只对集合新增的项在容器生成时淡入，滚动重用的行不闪。
[选中指示：侧边菜单 / 按钮组]
- 新增 SlidingIndicator 基类：选中项变化时 0.25 秒从旧形状过渡到新形状（位置、大小、圆角一起插值），TabIndicator 改为继承它（用法不变）。
  开关统一为 pf:SlidingIndicator.IsAnimated（可继承，pf:TabIndicator.IsAnimated 是同一个属性）。
- 新增 SideMenuIndicator：侧边菜单选中项左侧 4 px 主色条滑动，跨分组也滑，随内容滚动；默认样式与 SideMenuAccordion 都有。
- 新增 ButtonGroupIndicator：单选按钮组（RadioButton）的选中描边滑动，首、中、尾项圆角一起过渡；只画描边，所以填充型 ButtonGroupSolid 不用它。
- 分页（Pagination）不做：每次翻页都重新生成页码按钮，滑动没有意义。
[Notification 修复]
- 滑入 / 滑出改为在窗口内部移动内容，窗口一出现就停在最终位置：以前移动整个窗口，主屏右侧接了副屏时会从副屏滑进来、滑到副屏上，移动窗口也不流畅。
- 按主屏工作区的右下角定位（以前用宽高，任务栏在左边或上边时位置偏）。
- 同时开着多条时新的叠在上面，不再重叠在同一位置；中间一条关掉后，上面的依次回落补上空位（0.25 秒）。
[SideMenu 点击卡顿]
- SideMenuItem 点击后的选中（以及由它引起的 SelectedItem 变化、Command、导航）不再在鼠标抬起里同步执行，改为界面先画出一帧就执行，不等动画。
  想让涟漪铺满后再切页，可设 SideMenu.SelectionDelay（毫秒，默认 0，可继承；关闭动画时总按 0），例如 150。
  现在侧边菜单项的涟漪 0.15 秒内铺满（新增 RippleAssist.ReleaseFillDuration，松开后铺满的最长用时，默认 300 ms 与原来一样）。UI 繁忙时连续点击只执行最后一次，不再逐个排队导航。
  行为变化：鼠标抬起返回时 IsSelected 还没变；依赖“点击后立即读 IsSelected”的代码要改为订阅 Selected / SelectionChanged。
- SlidingIndicator（侧边菜单、TabControl、按钮组的指示）排版时只重新取已缓存选中项的位置，不再每次遍历宿主的可视树；
  SideMenu 由 ViewModel 设置 SelectedItem 时色条也跟着走。
[主题切换过渡 ThemeTransition]
- 新增 ThemeTransition.Apply(mode, 按钮) / Run(按钮, 切换动作)：新主题从按钮处以圆形扩散到整个窗口（含标题栏），默认 500 ms。
  旧画面直接从屏幕抓取、盖在窗口内容最上层，换好主题并画完一帧后才开始扩散；不用透明窗口，动画期间不重新排版。
  没放完又切换时从当前画面接着扩散；跟随 AnimationAssist，关闭动画时直接切换。
[样式变体修复]
- 状态色变体（Badge、Label、ProgressBar、ProgressButton、ToggleButton、RepeatButton、SplitButton、RadioButtonSameAsButton）的文字改用 On* 前景色：
  浅色主题下不再是彩底黑字，警告色统一配黑字；Primary 变体的底色与 ButtonPrimary 一样改为深一档主色。实心分组按钮、胶囊标签、分页选中项同样改为白字。
- Pagination：左右箭头在高度不受限的容器里会撑到几百像素，现固定为控件高度；同一窗口里多个 Pagination 不再互相取消选中。
- 按钮类控件高度较小时文字不再被裁掉或偏下（ElasticPadding）；ListBoxCustom 系列列表项文字跟随主题，并支持 Padding。
- RelativePanel：附加属性后设或改变时重新排版（原来用 ElementName 绑定时位置不对）。
  行为变化：FlexPanel 不换行时，FlexEnd / Center 按面板高度对齐，原来只在这一行自身高度内对齐。
[对比度与模板修复]
- 列表、树、搜索下拉框的选中行和菜单勾选框改用 DarkPrimaryBrush 底加 OnPrimaryBrush 字；状态色当文字的地方（选项卡、表格排序、虚线按钮、Growl、启动屏日志）改用 *TextBrush。
- 输入类控件的下拉箭头、微调箭头、清除按钮改用 SecondaryTextBrush，不再随边框变色；三种下拉框的弹层四边都有边线；卡片外框和 Divider 线变淡，Divider 标题改为 12 号次级文字色。
- 新增 PropertyGrid.ShowSearchBar（默认 true）。行为变化：ShowSortButton=False 不再连搜索栏一起隐藏，两个都要隐藏时另设 ShowSearchBar=False。
- 行为变化：NumericUpDown 的上下箭头改为 RepeatButton，按住会连续加减、ValueChanged 连续触发，点击时输入框不丢焦点。
- 输入框为空时不显示清除按钮，正在输入时也会显示（方便触摸屏）；校验错误文字不再挡住下面的控件；禁用的 Plus 输入框边框不再淡到看不见。
- 行为变化：条纹进度条的条纹画在模板里，Foreground 只管填充色，可以是任意画刷；原来自己写整幅条纹 DrawingBrush 的，改为只设颜色。
- 新增高度键 CompactControlHeight 28、RegularControlHeight 32、TouchControlHeight 44，控件默认高度不变。
[性能]
- 滚动条滑块悬停改用缩放动画，不再每帧重新排版；模板里的圆角绑定改为 TemplateBinding；几处渐变和缓动冻结；SlidingTabContainer 滑块去掉阴影。
- SideMenuItem 去掉选中高亮的延迟遮罩（ListBox、TreeView 不变）。
[外观调整]
- Label 状态样式、状态胶囊改为 13% 状态色浅底配同色文字；Tag 高 30 改 26，文字上下居中，选中改为主色浅底；Header 徽章随文字变宽，不再截断。要实底的 Label 自己设 Background 和 Foreground。
- 切换按钮选中改为主色浅底、主色边和主色字，彩色样式选中时内缩一圈细描边；开关重画为 40×20（.Small 32×16），默认高度 24 改 20，自定义高度时仍按比例缩放。
- 滑块、区间滑块、预览滑块：轨道 4 px 圆头，圆钮是 2 px 主色圆环，去掉阴影；步骤条连接线 2 px，已完成节点是实底对勾。
- 侧边菜单选中项改为圆角块加 3×16 短色条，SideMenuIndicator.BarWidth 默认 4 改 3。
- 输入框底边比其余三边深（新画刷 InputBorderBrush）；按钮、卡片、对话框和弹层加顶缘高光（ControlElevationBorderBrush、FloatingBorderBrush）。
  注意：输入控件默认 BorderBrush 现在是渐变画刷，代码里强转 SolidColorBrush 或对它做 ColorAnimation 的要改。
- 浅色主题的文字和边框改为冷灰，辅助文字加深到 4.5:1 以上；主色、成功、危险文字色略加深。深色主题的已有颜色不变。
- Up / Down / Left / Right / Close / Calendar / Clock / Search / EyeOpen / EyeClose 这 10 个几何换成与 PackIcon 同一套图形，键名不变；窗口关闭按钮改用 WindowCloseGeometry，外观不变。
- 新增画刷键 PrimaryTintBrush、SuccessTintBrush、InfoTintBrush、WarningTintBrush、DangerTintBrush。
- 修复：浅色主题下时钟表头、选中的钟点、翻页时钟是绿底黑字，改为白字。
[按需加载 DeferredContent]
- 新增 DeferredContent：内容写成 DataTemplate，页面先只建框架，模板内容在 UI 线程空闲时分批构建（Background 优先级，每批约 8 ms），
  批与批之间界面照常响应、动画不停。Mode = Idle（默认，按顺序空闲时建）/ WhenVisible（滚到可见区域上下一屏内才建）；
  构建前占 PlaceholderHeight（默认 200）；IsContentLoaded、LoadNow()。模板里的 x:Name 不生成后台字段，模板外不能 ElementName 引用模板里的元素。
- 控件很多的页面建议按章节放进多个 DeferredContent，第一屏的内容不放（立即显示）。
[删除（不兼容）]
- Chip（改用 Tag）、PopupWindow（改用 Prism 对话框或 pf:Window）、pf:NotifyIcon（系统托盘改用 WinForms NotifyIcon）。
- 零引用的移植残留：ISingleOpen、SingleOpenHelper、SpeTextBlock（TimeBar 从未移植）。
- 半成品附加属性：EdgeElement.TopContent / RightContent / BottomContent（没有模板显示，只设其中一个还会让列表项多出左侧空位）、
  IconElement.Image、InfoElement.MaxContentHeight（都没有任何模板或代码使用）。
[修复]
- 新增 ElasticPadding（可收缩内边距）：空间不够时先按比例缩小内边距再裁剪内容。按钮类模板改用它，
  设了较小 Height / Width 或较大字号后文字不再被内边距挤掉一半；默认尺寸下外观不变。
- PropertyGrid 的 DatePropertyEditor / TimePropertyEditor：原来都建 DateTimePicker 却绑 DatePicker.SelectedDate / TimePicker.SelectedTime，
  值绑不上；现在分别用 pf:DatePicker 和 pf:TimePicker。
[弹出层材质（新增，默认关闭）]
- 新增 PopupMaterial：IsEnabled 全局开关；附加属性 UseMaterial（可继承，单个控件或一片区域覆盖全局开关）。开启后右键菜单、ToolTip、
  下拉框、子菜单等弹出层窗口用系统亚克力模糊，底色换成半透明区域色（TintOpacity，默认 0.72），去掉自绘阴影并改为方角
  （系统模糊作用在整个弹出层矩形上）；Growl 改用半透明底 FloatingTintBrush 加细高光描边，DialogOverlay 遮罩改用浅色雾面 FloatingScrimBrush。
  远程桌面、关闭透明效果、软件渲染或系统低于 Win10 1809 时保持实底。只读附加属性 IsActive 供模板判断。
[半透明窗口]
- pf:Window 的 BackdropType 不再只限 Win11 22H2：Win10 1809 起和 Win11 21H2 上换成系统亚克力模糊（方角，拖动时临时换普通模糊避免卡顿）。
- 新增 MaterialOpacity（0～1，默认 0.3）：叠在材质上的主题背景色浓度，切换主题自动更新；新增只读 IsMaterialActive、MaterialTintBrush。
  Win11 上材质生效时去掉窗口自绘的 1px 方形描边，由系统画圆角边框和阴影（Win10 系统模糊保留描边）。
  材质生效时去掉 WS_SYSMENU，系统不再在透明标题栏下面画自己的标题栏按钮（原先看起来像重影）；Alt+空格不再弹出系统菜单。
  材质生效时由模板把窗口底色换成 MaterialTintBrush、标题栏改透明，不改 Background 本身（下游在窗口上设的背景不受影响）。
- 新增 FocusEffect（输入控件焦点效果）：附加属性 Mode（FocusEffectMode：Underline 默认 / Border / None，可继承）与 IsActive
  （由 PF.UI.Resources 的模板触发器设置）；效果画在装饰层上，优先画在模板里名为 border / PART_Border 的元素上。
  尊重 BorderElement.IsFocusAnimationEnabled 与 Windows“动画效果”开关。
- DataGridAttach.IsRowRippleEnabled 默认值改为 True（行点击水波纹默认开启）。
- 新增 WallpaperBackdrop（仿 Mica 窗口背景）：不用系统模糊，读桌面壁纸缩小、模糊一次，按窗口位置取对应一块做背景，
  叠主题色（TintOpacity）。Win10 / Win11、远程桌面、软件渲染下都一样，不会发黑；切换主题、更换壁纸自动更新。
  WallpaperBackdrop.Attach(window, tintOpacity) 套用。
- 新增 WindowMaterial 静态类：IsTranslucencyAvailable 等能力检测，OSVersion / IsWindows11 / OSDescription（系统版本说明，供界面或日志显示）。远程桌面、Windows 关闭透明效果、软件渲染时自动回到实底，
  透明效果开关变化时自动重新判断。
[合并]
- CalendarWithClock 与 CalendarWithListClock 合并为一个类：新增 ClockMode（Dial 表盘 / List 列表），
  日历和时钟在第一次用到时才创建；CalendarWithListClock 保留为薄壳（ClockMode 默认 List），旧代码不用改。
[命名空间（不兼容，下游未使用）]
- GlowWindow 用到的 ChangeScope、GlowBitmap、GlowBitmapPart、GlowDrawingContext、GlowEdge 从 PF.UI.Shared.Data
  移到 PF.UI.Controls（它们本来就在本程序集里）。
### 1.4.0 — 主题与 Win11 窗口（次版本），同时提供 net8.0-windows 与 net10.0-windows 两套程序集
[须与 PF.UI.Resources 2.4.0、PF.UI.Shared 1.2.0 一起升级]
[新增]
- pf:Window 的 Win11 能力：CornerPreference（默认圆角）、UseDarkTitleBar（默认跟随主题，ThemeManager
  切换主题时自动更新）、BackdropType（Mica / Acrylic / Mica Alt，默认 None）、IsSnapLayoutEnabled
  （默认关闭）、RefreshTitleBarTheme()。Win10 及更早系统上自动无效。
[修复]
- PopupWindow 取主色画刷改从应用资源取（主题画刷已移到色板字典）。
### 1.3.0 — 性能优化（次版本），同时提供 net8.0-windows 与 net10.0-windows 两套程序集
[须与 PF.UI.Resources 2.3.0、PF.UI.Shared 1.1.1 一起升级]
[性能]
- PackIcon：同一图标的几何只解析一次并冻结共享；新增只读属性 Geometry；不再需要启动时 Prewarm
  （方法保留，可选调用）。
- PropertyGrid：编辑器在属性项第一次显示时才创建，同类型的默认编辑器解析结果复用；配合样式改动，
  分组模式下也能虚拟化。注意：PropertyItem.EditorElement 在该项显示前为 null。
- DateTimePicker：下拉日历在第一次打开时才创建。DateTimeSelector：开始、结束两个日历在第一次打开时
  才创建（新模板部件 PART_StartCalendarHost / PART_EndCalendarHost，旧自定义模板仍可用）。
- FluidMoveBehavior：IsActive=False 时不再订阅 LayoutUpdated。
- ImageViewer：大图模式解码缓存可控，新增静态 DecodeCacheBudgetBytes、DecodeCacheBytes、
  TrimDecodeCache(long)、ClearDecodeCache()。
[修复]
- Growl：窗口关闭时把它里面登记的面板从静态字典移除（原先会一直持有已关闭的窗口，之后的提示显示到
  看不见的面板上）；自动创建的默认面板改为从它自己所在的 AdornerLayer 移除。
[新增]
- DataGridAttach.SelectionUnit / IsRowSelected（可继承附加属性，供单元格样式使用），
  DataGridAttach.IsRowRippleEnabled（行点击水波纹，默认关闭）。
### 1.2.2 — 修复与小清理（补丁版），同时提供 net8.0-windows 与 net10.0-windows 两套程序集
[须与 PF.UI.Resources 2.2.2、PF.UI.Shared 1.1.1 一起升级]
[合并 review/perf-bugfix]
- 截图每次泄漏一整屏非托管内存与 GDI 句柄；GetWindowPlacement / AttachThreadInput 封送错误
  （退出全屏后窗口消失、从托盘恢复无法置前）；LoadingCircle/LoadingLine 动画累积且隐藏不停；
  Drawer 动画越积越多；Notification 计时器不停；Ribbon 事件重复挂；EventToCommand 改弱事件；
  PinBox 二次加载失效；Window 关闭被取消后钩子丢失；Growl 关闭重入。
[性能]
- SearchComboBox：过滤改用控件私有视图，不再改 ItemsSource 的共享默认视图（同一集合绑在别的
  列表上不会被一起过滤）；SearchFunc 每次过滤只调用一次；缓存 DisplayMemberPath 反射；
  输入 300 ms 防抖；关闭下拉时清空搜索。注意：绑定集合后 ItemsSource 读回的是控件内部的视图。
- RunningBlock、AnimationPath：不可见时暂停，重新可见再恢复；RunningBlock 在 IsRunning=false
  时尺寸变化不再自己跑起来。
- SearchBar、SideMenuItem：命令 CanExecuteChanged 改弱事件，离开的视图可回收。
[新增]
- Screenshot.Captured 实例事件；静态事件 Snapped 保留兼容（页面级订阅须在销毁时退订）。
- XAML 统一命名空间：xmlns:pf="https://powerfocus.com.cn/pf/ui"，原 clr-namespace 写法照常可用。
### 1.2.1 — 重新发布，代码与 1.2.0 相同

- 与 PF.UI.Resources 2.2.1 配套，两包仍须一起升级。


### 1.2.0 — ImageViewer 大图模式 + 缩放改为矩阵变换

[必须与 PF.UI.Resources 2.2.0 一起升级]
- ImageViewer 的模板结构随之调整（图片外包 Canvas、新增解码加载动画），新控件配旧模板、
  旧控件配新模板都会显示异常。

[新增：大图模式]
- ImageViewer.DecodeMaxSide（默认 0 = 旧行为）：> 0 且 Uri 为本地文件时，后台线程按长边上限
  等比降采样解码；解码中只读属性 IsDecoding=true；内存缓存 384MB、同时最多解码 2 张、不锁原图文件。
- 缩放比例与 1:1 仍按原图像素计；大图模式下「保存」改为复制原图文件（保持原格式）。
- 实测 16384x16384 / 170MB PNG：UI 线程最长停顿 24ms（旧行为首次显示卡约 0.9s），缓存命中 0ms。

[性能：缩放/平移/旋转]
- 合成一个 MatrixTransform 挂在 RenderTransform 上，交互只改矩阵，主图不再重新布局。
- 滚轮改为按 x1.2 倍率、以鼠标为中心缩放（原为固定加减 20%）。
- 视口尺寸变化时若仍处于「适应窗口」状态则重新适应（修复页签内首次显示按 0 尺寸算错缩放）。
- 导航小窗改用 DrawingBrush 直接引用位图，不再用 VisualBrush 重画主图。
- 旋转、1:1 不再播放过渡动画（立即生效）。

[修复]
- ImgPath 改用 Uri.LocalPath：路径含中文时「打开」按钮找不到文件。

[兼容]
- 公开属性名、模板部件名不变。ImageWidth/ImageHeight/ImageMargin 改为只读语义
  （反映当前显示尺寸与位置），外部写入不再生效。


### 1.1.0 — 多语言适配 + CalendarWithListClock 区域性修复

[行为变更]
- CalendarWithListClock 内部 Calendar 不再写死 Language="zh-CN" 与
  FirstDayOfWeek=Sunday。此前该控件被永久锁定为中文（Calendar 一旦被显式赋过
  Language 就会忽略 CurrentCulture），且一周起始日与同库 CalendarWithClock 不一致。
  现改为跟随当前区域性：中文环境下星期行由「日一二三四五六」变为「一二三四五六日」，
  若需固定周日开头请在使用处显式设置 FirstDayOfWeek。

[多语言]
- PopupWindow 默认标题、ImageViewer 的保存对话框筛选器与尺寸错误提示改经
  PF.UI.Shared 的 LanguageManager 取用，与 XAML 共用同一份文案字典。
  ImageViewer 的筛选器改为每次弹窗前现取，不再在静态构造中固化。


### 1.0.1 (2026-07-03) — LoadingLine 掉帧修复

[性能修复]
- LoadingLine 圆点位移动画由 Margin（依赖动画，每帧强制 UI 线程重新 Measure/Arrange）
  改为 RenderTransform 上的 TranslateTransform.X（独立动画，走渲染线程），
  消除 Splash 等宿主场景下动画掉帧、不跟手的问题；起始错位仍由 Margin 静态设置
  一次，不再参与逐帧动画。写法对齐同目录 LoadingCircle（RotateTransform.Angle）
  已验证可行的独立动画模式。

### 1.0.0 - 初始版本

## PF.UI.Shared

### 3.3.0 — 新增品牌主色与界面密度，另有修复；与 PF.UI.Controls / PF.UI.Resources 同步版本号
[新增]
- ThemeManager.ApplyAccent(颜色)：换品牌主色，传 null 恢复默认的绿色。按钮、选中、焦点、进度条等一起变，文字颜色自动调整保证看得清；切换主题或风格后仍然保留。成功、警告、危险、信息这几种状态色不变。
- ThemeManager.ApplyDensity(UIDensity)：界面密度，Compact 紧凑（控件高 28）/ Standard 标准（30，默认，与原来一样）/ Touch 触摸（44）。
  页面里写死的 Height、Padding 和 *.Small 样式不跟随；想跟随的改用 DynamicResource 引用 DefaultControlHeight、ControlPadding、TableRowHeight 等键。
[修复]
- ThemeManager：只在 App.xaml 里合并了深色或扁平色板、没调用过 ApplyTheme 的程序，第一次切换风格或主题时会变回浅色微浮雕；现在先按已合并的色板认出当前外观。
- ResourceHelper：从多个 UI 线程取资源不再抛跨线程异常；没有 Application 时返回空，不再报空引用。
- WindowHelper.GetActiveWindow：不再给还没显示的窗口提前创建句柄（之后就不能再设 AllowsTransparency）。
- 任务栏自动隐藏的判断：任务栏只设了"总在最前"时不再误判为自动隐藏。
- TouchDragMoveWindowHelper：停用时释放鼠标捕获，不会再出现窗口里的按钮点不到。
- MouseHook：多停一次不会把别处还在用的钩子卸掉；某个订阅方抛异常时，鼠标消息仍会传给其他程序。
- LanguageManager.FailedDictionaries 只保留最近一次切换的失败项。
[其他]
- 包内附带 XML 注释文档，写代码时能看到成员说明。

### 3.2.0 — 新增界面风格：微浮雕（默认，与 3.1.0 外观相同）/ 扁平（2.x 的配色和侧边菜单）
[新增]
- 枚举 UIStyle（Emboss / Flat）；ThemeManager.Style、ThemeManager.ApplyStyle(style)，与深浅主题互相独立，共四种组合。
- ThemeManager.State：供 XAML 触发器绑定当前风格（Style / IsFlat）。
- ThemeChanged 在切换界面风格时也会触发。不调用 ApplyStyle 的程序外观和行为不变。

### 3.1.0 — 与 PF.UI.Controls / PF.UI.Resources 同步版本号。
[行为变更] ResourceHelper.GetResourceInternal 先用程序已载入的资源，找不到才单独载入整套主题（正常启动不再多载入一份）。
  程序用同名键覆盖了控件库资源的，库内部用到时现在也会取到覆盖后的。

### 3.0.0 — 主版本：删除无人使用的控件与资源，三包统一版本号，同时提供 net8.0-windows 与 net10.0-windows 两套程序集
[PF.UI.Controls、PF.UI.Resources、PF.UI.Shared 统一为 3.0.0，包之间精确依赖，必须一起升级]
[说明] Controls 1.2.2～1.4.0、Resources 2.2.2～2.4.0、Shared 1.1.1～1.2.0 是分批开发时的版本号，
  没有单独发布，下面各段的改动都包含在 3.0.0 里。
[动画开关]
- 新增 AnimationAssist（PF.UI.Shared.Tools）：IsEnabled = Windows「动画效果」打开 且 不在远程桌面 且 !ForceDisabled；
  ForceDisabled 供程序自己关闭全部动画；Changed 事件与 State（INotifyPropertyChanged，XAML 绑定用），运行中切换立即生效。
- 行为变化：AnimationHelper.IsAnimationEnabled 改为读 AnimationAssist.IsEnabled，远程桌面会话下库里的动画也不再播放。
  限帧继续用已有的 ConfigHelper.Instance.SetTimelineFrameRate(30)（启动时、任何动画创建前调用）。
[切页]
- TransitionMode 末尾新增 FadeSlideUp（已有枚举值不变）。
[删除（不兼容）]
- MaterialColors 调色板（PF.UI.Shared.Data.MaterialColors，19 套色板）移到演示程序；NotifyIconInfoType 枚举；
  NullableToVisibilityConverter、BrushRoundConverter。
- 移植残留、库内和下游都没有使用的类型：MessageBoxInfo；OperationResult、OperationResult<T>、ResultType；ColorRange；
  HatchBrushGenerator、HatchStyle；ImageCodecInfo、ImageCodecFlags；ComparerGenerator、DateTimeRangeComparer；
  IconHelper、SecurityHelper；InputClickHelper、SplashScreenHelper；GlobalShortcut、KeyboardHook、KeyboardHookEventArgs、
  ClipboardHook、SystemMenuHook（全局键盘钩子容易被安全软件误报，需要全局热键时请用 RegisterHotKey）。
- InteropValues：托盘用的 NOTIFYICONDATA、TRAYDATA、TBBUTTON 与 NIF_* / NIM_* / NIIF_* / TB_GETBUTTON / TB_BUTTONCOUNT 常量，
  ProcessAccess、AllocationType、MemoryProtection、FreeType、IStream、StreamConsts、ImageCodecInfoPrivate、ComStreamFromDataStream。
- InteropMethods：没有调用方的 37 个 P/Invoke，包括托盘与跨进程读内存（Shell_NotifyIcon、FindWindow / FindWindowEx、OpenProcess、
  VirtualAllocEx / VirtualFreeEx、ReadProcessMemory、CloseHandle、RegisterWindowMessage、SetForegroundWindow）、
  17 个 Gdip* 图像函数、DwmGetColorizationColor、EnableMenuItem、GetPixel、ExtractIconEx，以及只给已删钩子用的
  AddClipboardFormatListener / RemoveClipboardFormatListener、GetSystemMenu、InsertMenu。
  保留：ConfigHelper（框架在用）、HsbExtensions（ColorPicker 在用）、RegexPatterns、MouseHook（截图在用）。
[命名空间（不兼容，下游未使用）]
- FullScreenHelper 从 PF.Controls 移到 PF.UI.Shared.Tools.Helper。
### 1.2.0 — 主题管理（次版本），同时提供 net8.0-windows 与 net10.0-windows 两套程序集
[须与 PF.UI.Controls 1.4.0、PF.UI.Resources 2.4.0 一起升级]
[新增]
- ThemeManager：ApplyTheme(ThemeMode.Light / Dark / System) 只替换色板字典；System 跟随 Windows 深浅设置；
  ThemeChanged 事件；IsDarkBackground(element) 按当前色板判断深浅。
- ThemeMode 枚举；InteropValues.DwmWindowAttribute 增加深色标题栏、圆角、系统背景材质三个属性编号。
### 1.1.1 — 同时提供 net8.0-windows 与 net10.0-windows 两套程序集
[须与 PF.UI.Controls 1.2.2 或 1.3.0、PF.UI.Resources 2.2.2 或 2.3.0 配套]
- 修复 GetWindowPlacement 按值传结构、AttachThreadInput 参数按指针封送（来自 review/perf-bugfix）。
- 转换器（Tools.Converter）、工具（Tools）、数据类型（Data）加入统一 XAML 命名空间
  https://powerfocus.com.cn/pf/ui，一个 pf 前缀即可引用控件和转换器。
### 1.1.0 — 新增全局语言管理器

[新增]
- LanguageManager：运行时热切换界面语言。控件库文案以 Lang.* 为键、经
  {DynamicResource} 引用；简体中文作为「地板」已烘进 PF.UI.Resources 的
  Themes/Default.xaml，下游不做任何配置时文案照常显示，非破坏性变更。
- Register(language, uri)：下游可在自己的程序集里放同键名字典并注册，同一语言
  可注册多份（库自带 + App 自有），按注册顺序合并，后注册者优先。
- Apply(language, syncCulture)：切换语言。目标语言未翻译的键自动回落到地板，
  不会出现空白文案。syncCulture 默认 false，置 true 时一并切换 CultureInfo，
  使 Calendar/DatePicker 的年月与星期名跟随（这些文案来自 .NET 而非资源字典），
  并强制刷新已渲染的日期控件。
- GetString(key, fallback)：C# 侧取文案，与 XAML 共用同一份字典。

### 1.0.0 - 初始版本
