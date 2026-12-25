using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;

namespace PF.UI.Shared.Tools;

/// <summary>
///     全局语言管理器：运行时热切换界面文案。
/// </summary>
/// <remarks>
///     <para>
///     机制：控件库文案以 <c>Lang.*</c> 为键、通过 <c>{DynamicResource}</c> 引用。简体中文作为
///     「地板」已烘进 <c>PF.UI.Resources</c> 的 <c>Themes/Default.xaml</c>，所以下游 App 不做
///     任何配置时文案照常显示。切换语言时，本类把目标语言字典追加到
///     <c>Application.Resources.MergedDictionaries</c> 末尾以覆盖地板——后合并者优先，
///     且目标语言未翻译的键会自动回落到地板，不会出现空白文案。
///     </para>
///     <para>
///     下游贡献语言：在自己的程序集里放一份同键名的 <see cref="ResourceDictionary" />，启动时调用
///     <see cref="Register" /> 注册即可；同一语言可注册多份字典（例如控件库自带的 en-US 加上
///     App 自己的 en-US），按注册顺序合并，后注册者可覆盖先注册者。
///     </para>
/// </remarks>
public static class LanguageManager
{
    /// <summary>
    ///     基准语言（地板）。其控件库文案已烘进 Default.xaml，无需也不应再注册字典。
    /// </summary>
    public const string BaseLanguage = "zh-CN";

    private static readonly Dictionary<string, List<Uri>> Registered =
        new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    ///     当前挂在 Application.Resources 末尾的覆盖层；基准语言下为 null。
    /// </summary>
    private static ResourceDictionary? _overlay;

    /// <summary>
    ///     加载失败的语言字典及其异常，供排查漏配的 URI；失败项会被跳过而不中断切换。
    /// </summary>
    public static IList<(Uri Uri, Exception Error)> FailedDictionaries { get; } =
        new List<(Uri, Exception)>();

    static LanguageManager()
    {
        // 控件库自带的英文包
        Register("en-US", new Uri(
            "pack://application:,,,/PF.UI.Resources;component/Languages/en-US.xaml"));
    }

    /// <summary>
    ///     当前语言。
    /// </summary>
    public static string CurrentLanguage { get; private set; } = BaseLanguage;

    /// <summary>
    ///     可用语言列表（含基准语言）。
    /// </summary>
    public static IReadOnlyList<string> AvailableLanguages =>
        new[] { BaseLanguage }
            .Concat(Registered.Keys.Where(k =>
                !string.Equals(k, BaseLanguage, StringComparison.OrdinalIgnoreCase)))
            .ToList();

    /// <summary>
    ///     语言切换完成后触发。
    /// </summary>
    /// <remarks>
    ///     静态事件：订阅方若生命周期短于进程（例如每次导航都重建的页面 ViewModel），
    ///     必须在销毁时退订，否则会被此事件长期持有而无法回收。
    /// </remarks>
    public static event EventHandler? LanguageChanged;

    /// <summary>
    ///     注册一份语言字典。同一语言可多次注册，按注册顺序合并（后注册者优先）。
    /// </summary>
    /// <param name="language">语言名，如 <c>en-US</c>；大小写不敏感。</param>
    /// <param name="dictionaryUri">字典的 pack URI。</param>
    public static void Register(string language, Uri dictionaryUri)
    {
        if (string.IsNullOrWhiteSpace(language))
        {
            throw new ArgumentException("语言名不能为空。", nameof(language));
        }

        if (dictionaryUri is null)
        {
            throw new ArgumentNullException(nameof(dictionaryUri));
        }

        if (!Registered.TryGetValue(language, out var list))
        {
            Registered[language] = list = new List<Uri>();
        }

        if (!list.Contains(dictionaryUri))
        {
            list.Add(dictionaryUri);
        }

        // 若注册的正是当前语言，立即生效（下游在切换后才注册的场景）
        if (string.Equals(language, CurrentLanguage, StringComparison.OrdinalIgnoreCase))
        {
            Apply(language);
        }
    }

    /// <summary>
    ///     切换语言。传入 <see cref="BaseLanguage" /> 会卸掉覆盖层、回到地板。
    /// </summary>
    /// <param name="language">目标语言名；未注册过的语言等同于只用地板。</param>
    /// <param name="syncCulture">
    ///     是否同时切换 <see cref="CultureInfo.CurrentCulture" />。默认 false。
    ///     <para>
    ///     置为 true 时，日期/数字格式与 WPF 内置控件（Calendar、DatePicker 等）的月份、
    ///     星期名也会跟着切换——这些文案由 .NET 的 CultureInfo 提供，不在本库的资源字典里，
    ///     只改语言字典是切不动的。同时会给已经渲染出来的日期控件补一次刷新，
    ///     因为它们只在创建时读取一次 CurrentCulture。
    ///     </para>
    ///     置为 false 时只切本库文案，日期格式保持不变，由 App 自行决定。
    /// </param>
    public static void Apply(string language, bool syncCulture = false)
    {
        if (string.IsNullOrWhiteSpace(language))
        {
            throw new ArgumentException("语言名不能为空。", nameof(language));
        }

        var app = Application.Current;
        if (app is null)
        {
            // 设计器/单元测试等无 Application 的场景：只记录，不操作资源
            CurrentLanguage = language;
            return;
        }

        // 卸掉上一次的覆盖层，避免层层累加
        if (_overlay is not null)
        {
            app.Resources.MergedDictionaries.Remove(_overlay);
            _overlay = null;
        }

        // 只留这一次切换的失败项，不然每切一次就多一条
        FailedDictionaries.Clear();

        // 地板之外的语言才需要挂覆盖层
        if (Registered.TryGetValue(language, out var uris) && uris.Count > 0)
        {
            var overlay = new ResourceDictionary();
            foreach (var uri in uris)
            {
                try
                {
                    overlay.MergedDictionaries.Add(new ResourceDictionary { Source = uri });
                }
                catch (Exception ex)
                {
                    // 单份字典加载失败（URI 写错、程序集未引用等）不应中断整次切换：
                    // 跳过它，相关文案回落到地板，症状可见但不崩。
                    FailedDictionaries.Add((uri, ex));
                }
            }

            if (overlay.MergedDictionaries.Count > 0)
            {
                // 追加到末尾：后合并者优先，未翻译的键回落到 Default.xaml 里的地板
                app.Resources.MergedDictionaries.Add(overlay);
                _overlay = overlay;
            }
        }

        CurrentLanguage = language;

        if (syncCulture)
        {
            SyncCulture(app, language);
        }

        // 静态事件没有实例可作 sender，按惯例传 null
        LanguageChanged?.Invoke(null!, EventArgs.Empty);
    }

    /// <summary>
    ///     把 CultureInfo 与各窗口的 Language 切到目标语言，并刷新已渲染的日期控件。
    /// </summary>
    private static void SyncCulture(Application app, string language)
    {
        CultureInfo culture;
        try
        {
            culture = new CultureInfo(language);
        }
        catch (CultureNotFoundException)
        {
            // 语言名不是合法的 culture（例如自定义的 "kids-mode"）：只切文案，不动格式
            return;
        }

        CultureInfo.CurrentCulture = culture;
        CultureInfo.CurrentUICulture = culture;
        CultureInfo.DefaultThreadCurrentCulture = culture;
        CultureInfo.DefaultThreadCurrentUICulture = culture;

        var xmlLang = XmlLanguage.GetLanguage(culture.IetfLanguageTag);
        foreach (Window window in app.Windows)
        {
            window.Language = xmlLang;
            RefreshDateControls(window);
        }
    }

    /// <summary>
    ///     Calendar / DatePicker 只在创建时读一次 CurrentCulture，已渲染的实例不会自动重算
    ///     表头的年月与星期名，须强制其重建视觉树。
    /// </summary>
    /// <remarks>
    ///     实测对已渲染实例只有两种手段有效：挪动 DisplayDate、重新套用 Template；
    ///     InvalidateVisual、UpdateDefaultStyle、改 Language 都无效。这里选后者，因为
    ///     挪动 DisplayDate 会被 CalendarWithListClock 之类的包装控件拦截而失效，
    ///     且会触发 DisplayDateChanged，可能干扰宿主的业务逻辑。
    /// </remarks>
    private static void RefreshDateControls(DependencyObject root)
    {
        var count = VisualTreeHelper.GetChildrenCount(root);
        for (var i = 0; i < count; i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);

            if (child is System.Windows.Controls.Calendar or DatePicker)
            {
                ReapplyTemplate((Control)child);
            }

            RefreshDateControls(child);
        }
    }

    /// <summary>
    ///     卸下再装回模板，迫使控件重建视觉树并按当前 culture 重新格式化。
    /// </summary>
    private static void ReapplyTemplate(Control control)
    {
        var template = control.Template;
        if (template is null)
        {
            return;
        }

        control.Template = null;
        control.ApplyTemplate();
        control.Template = template;
        control.ApplyTemplate();
    }

    /// <summary>
    ///     取一条文案，供 C# 侧（ViewModel、消息弹窗等）使用，与 XAML 共用同一份字典。
    /// </summary>
    /// <param name="key">资源键，如 <c>Lang.Confirm</c>。</param>
    /// <param name="fallback">找不到时的返回值；默认返回键名本身，便于暴露漏翻。</param>
    public static string GetString(string key, string? fallback = null)
    {
        if (string.IsNullOrEmpty(key))
        {
            return fallback ?? string.Empty;
        }

        if (Application.Current?.TryFindResource(key) is string s)
        {
            return s;
        }

        return fallback ?? key;
    }
}
