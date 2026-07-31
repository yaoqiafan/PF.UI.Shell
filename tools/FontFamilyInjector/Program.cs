using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Windows;
using System.Windows.Markup;
using System.Xml;

// 强制加载 WPF 相关程序集与 PF.UI.Controls，供反射使用
_ = typeof(Window);
_ = typeof(PF.UI.Controls.Window);

const string SetterMarkup = "<Setter Property=\"FontFamily\" Value=\"{DynamicResource GlobalFontFamily}\" />";

bool write = args.Contains("--write");
bool verify = args.Contains("--verify");
string? only = args.FirstOrDefault(a => a.StartsWith("--only="))?["--only=".Length..];

string repoRoot = FindRepoRoot(AppContext.BaseDirectory);
string themesDir = Path.Combine(repoRoot, "PF.UI.Resources", "Themes");

var knownAssemblies = new[]
{
    typeof(System.Windows.Window).Assembly,           // PresentationFramework
    typeof(System.Windows.DependencyObject).Assembly, // WindowsBase
    typeof(System.Windows.Media.Visual).Assembly,      // PresentationCore
    typeof(PF.UI.Controls.Window).Assembly,            // PF.UI.Controls
};

var xmlnsMap = BuildXmlnsMap(knownAssemblies);

var files = Directory.GetFiles(themesDir, "*.xaml", SearchOption.AllDirectories)
    .Where(f => !Path.GetFileName(f).Equals("Default.xaml", StringComparison.OrdinalIgnoreCase))
    .Where(f => only == null || f.Replace('\\', '/').Contains(only.Replace('\\', '/'), StringComparison.OrdinalIgnoreCase))
    .OrderBy(f => f, StringComparer.OrdinalIgnoreCase)
    .ToArray();

int totalStyles = 0, injected = 0, alreadySet = 0, noFontFamilyProp = 0, unresolved = 0, filesChanged = 0;
var unresolvedDetails = new List<string>();
var missingForVerify = new List<string>();
var noFontFamilyPropTypes = new HashSet<string>();

foreach (var file in files)
{
    var text = File.ReadAllText(file);
    var stats = new FileStats();
    var edits = AnalyzeFile(text, xmlnsMap, stats);

    totalStyles += stats.TotalStyles;
    injected += stats.Injected;
    alreadySet += stats.AlreadySet;
    noFontFamilyProp += stats.NoFontFamilyProp;
    unresolved += stats.Unresolved;
    foreach (var d in stats.UnresolvedDetails)
        unresolvedDetails.Add($"{Path.GetRelativePath(repoRoot, file)}: {d}");
    foreach (var t in stats.NoFontFamilyPropTypes)
        noFontFamilyPropTypes.Add(t);

    if (edits.Count == 0) continue;

    if (verify)
    {
        missingForVerify.Add($"{Path.GetRelativePath(repoRoot, file)}: {edits.Count} 处缺少 FontFamily Setter");
        continue;
    }

    if (write)
    {
        var sb = new StringBuilder(text);
        foreach (var edit in edits.OrderByDescending(e => e.Start))
        {
            sb.Remove(edit.Start, edit.End - edit.Start);
            sb.Insert(edit.Start, edit.NewText);
        }
        var hasBom = HasUtf8Bom(file);
        File.WriteAllText(file, sb.ToString(), new UTF8Encoding(hasBom));
        filesChanged++;
    }
}

Console.WriteLine($"扫描文件数        : {files.Length}");
Console.WriteLine($"Style 节点总数     : {totalStyles}");
Console.WriteLine($"待注入 / 已注入    : {injected}");
Console.WriteLine($"已有显式 Setter    : {alreadySet}");
Console.WriteLine($"TargetType 无该属性 : {noFontFamilyProp}");
foreach (var t in noFontFamilyPropTypes.OrderBy(x => x, StringComparer.OrdinalIgnoreCase))
    Console.WriteLine("    - " + t);
Console.WriteLine($"类型解析失败       : {unresolved}");
if (unresolvedDetails.Count > 0)
{
    Console.WriteLine("--- 解析失败详情（需人工核查） ---");
    foreach (var d in unresolvedDetails.Take(50))
        Console.WriteLine("  ! " + d);
}

if (verify)
{
    if (missingForVerify.Count > 0)
    {
        Console.WriteLine("--- 缺失 FontFamily Setter 的样式 ---");
        foreach (var m in missingForVerify)
            Console.WriteLine("  - " + m);
        return 1;
    }
    Console.WriteLine("校验通过：所有可设置 FontFamily 的样式均已注入。");
    return 0;
}

if (write)
{
    Console.WriteLine($"已改动文件数       : {filesChanged}");
}
else
{
    Console.WriteLine("（未加 --write，仅报告，未写入任何文件）");
}

return 0;

static string FindRepoRoot(string startDir)
{
    var dir = new DirectoryInfo(startDir);
    while (dir != null && !File.Exists(Path.Combine(dir.FullName, "PF.UI.slnx")))
        dir = dir.Parent;
    return dir?.FullName ?? throw new InvalidOperationException("未找到仓库根目录（PF.UI.slnx）");
}

static bool HasUtf8Bom(string path)
{
    using var fs = File.OpenRead(path);
    Span<byte> buf = stackalloc byte[3];
    int n = fs.Read(buf);
    return n == 3 && buf[0] == 0xEF && buf[1] == 0xBB && buf[2] == 0xBF;
}

static Dictionary<string, List<(string Namespace, Assembly Assembly)>> BuildXmlnsMap(Assembly[] assemblies)
{
    var map = new Dictionary<string, List<(string, Assembly)>>();
    foreach (var asm in assemblies)
    {
        foreach (var attr in asm.GetCustomAttributes<XmlnsDefinitionAttribute>())
        {
            if (!map.TryGetValue(attr.XmlNamespace, out var list))
                map[attr.XmlNamespace] = list = new List<(string, Assembly)>();
            list.Add((attr.ClrNamespace, asm));
        }
    }
    return map;
}

static Type? ResolveType(string rawTargetType, XmlReader reader,
    Dictionary<string, List<(string Namespace, Assembly Assembly)>> xmlnsMap, out string error)
{
    error = "";
    string typeRef = rawTargetType.Trim();
    if (typeRef.StartsWith('{'))
    {
        typeRef = typeRef.Trim('{', '}').Trim();
        if (typeRef.StartsWith("x:Type"))
            typeRef = typeRef["x:Type".Length..].Trim();
    }

    string prefix = "", localName = typeRef;
    int colon = typeRef.IndexOf(':');
    if (colon >= 0)
    {
        prefix = typeRef[..colon];
        localName = typeRef[(colon + 1)..];
    }

    string? ns = reader.LookupNamespace(prefix);
    if (ns == null)
    {
        error = $"无法解析前缀 '{prefix}'（TargetType=\"{rawTargetType}\"）";
        return null;
    }

    if (ns.StartsWith("clr-namespace:"))
    {
        var body = ns["clr-namespace:".Length..];
        string clrNs = body;
        string? asmName = null;
        int semi = body.IndexOf(';');
        if (semi >= 0)
        {
            clrNs = body[..semi];
            var asmPart = body[(semi + 1)..];
            int eq = asmPart.IndexOf('=');
            if (eq >= 0) asmName = asmPart[(eq + 1)..].Trim();
        }

        if (asmName != null)
        {
            var targetAsm = AppDomain.CurrentDomain.GetAssemblies()
                .FirstOrDefault(a => a.GetName().Name == asmName);
            var t = targetAsm?.GetType(clrNs + "." + localName);
            if (t != null) return t;
        }

        foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
        {
            var t = asm.GetType(clrNs + "." + localName);
            if (t != null) return t;
        }

        error = $"clr-namespace 类型未找到: {clrNs}.{localName}";
        return null;
    }

    if (xmlnsMap.TryGetValue(ns, out var candidates))
    {
        foreach (var (clrNs, asm) in candidates)
        {
            var t = asm.GetType(clrNs + "." + localName);
            if (t != null) return t;
        }
    }

    error = $"未在已知程序集中找到类型 '{typeRef}'（xmlns={ns}）";
    return null;
}

static List<Edit> AnalyzeFile(string text,
    Dictionary<string, List<(string Namespace, Assembly Assembly)>> xmlnsMap,
    FileStats stats)
{
    var lineOffsets = BuildLineOffsets(text);
    var edits = new List<Edit>();
    string newline = text.Contains("\r\n") ? "\r\n" : "\n"; // 保持与源文件一致的换行符，避免混用

    var settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit };
    using var sr = new StringReader(text);
    using var reader = XmlReader.Create(sr, settings);
    var lineInfo = (IXmlLineInfo)reader;

    // 栈帧：非 Style 元素记录为 null，Style 元素记录其 StyleRecord
    var stack = new List<StyleRecord?>();

    void Finalize(StyleRecord rec)
    {
        if (rec.ResolvedType == null)
        {
            stats.Unresolved++;
            stats.UnresolvedDetails.Add(rec.ResolveError);
            return;
        }

        if (rec.HasFontFamilySetter)
        {
            stats.AlreadySet++;
            return;
        }

        // 仅按元数据反射判断“FontFamilyProperty”静态字段是否存在，不触发目标类型的静态构造函数
        // （PF.UI.Controls 中部分控件的 cctor 会在无 WPF Application 上下文时因 pack:// URI 未注册而抛异常）
        const BindingFlags fieldFlags = BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy;
        bool hasProp = rec.ResolvedType.GetField("FontFamilyProperty", fieldFlags) != null;
        if (!hasProp)
        {
            stats.NoFontFamilyProp++;
            stats.NoFontFamilyPropTypes.Add(rec.ResolvedType.FullName ?? rec.ResolvedType.Name);
            return;
        }

        int tagEnd = FindTagEnd(text, rec.StartOffset); // '>' 的下标
        if (rec.IsEmpty)
        {
            int slash = tagEnd - 1;
            while (slash > rec.StartOffset && char.IsWhiteSpace(text[slash])) slash--;
            // text[slash] 应为 '/'；连同其前面的空白一并替换，避免残留多余空格
            int replaceStart = slash;
            while (replaceStart > rec.StartOffset && char.IsWhiteSpace(text[replaceStart - 1])) replaceStart--;
            string replacement = ">" + newline + "        " + SetterMarkup + newline + "    </Style>";
            edits.Add(new Edit(replaceStart, tagEnd + 1, replacement));
        }
        else
        {
            edits.Add(new Edit(tagEnd + 1, tagEnd + 1, newline + "        " + SetterMarkup));
        }

        stats.Injected++;
    }

    while (reader.Read())
    {
        if (reader.NodeType == XmlNodeType.Element)
        {
            if (reader.LocalName == "Style")
            {
                stats.TotalStyles++;

                int line = lineInfo.LineNumber, col = lineInfo.LinePosition;
                int startOffset = lineOffsets[line - 1] + (col - 1);

                string? rawTt = reader.GetAttribute("TargetType");
                Type? resolvedType = null;
                string resolveError = $"第 {line} 行: 无 TargetType（隐式继承/跳过）";
                if (rawTt != null)
                {
                    resolvedType = ResolveType(rawTt, reader, xmlnsMap, out resolveError);
                    resolveError = $"第 {line} 行: {resolveError}";
                }

                var rec = new StyleRecord
                {
                    StartOffset = startOffset,
                    IsEmpty = reader.IsEmptyElement,
                    ResolvedType = resolvedType,
                    ResolveError = resolveError
                };

                bool isEmpty = reader.IsEmptyElement;
                stack.Add(rec);
                if (isEmpty)
                {
                    stack.RemoveAt(stack.Count - 1);
                    Finalize(rec);
                }
            }
            else
            {
                if (reader.LocalName == "Setter" && stack.Count > 0)
                {
                    string? prop = reader.GetAttribute("Property");
                    if (prop == "FontFamily")
                    {
                        var parent = stack[^1];
                        if (parent != null) parent.HasFontFamilySetter = true;
                    }
                }

                if (!reader.IsEmptyElement)
                    stack.Add(null);
            }
        }
        else if (reader.NodeType == XmlNodeType.EndElement)
        {
            if (stack.Count > 0)
            {
                var top = stack[^1];
                stack.RemoveAt(stack.Count - 1);
                if (top != null) Finalize(top);
            }
        }
    }

    return edits;
}

static int[] BuildLineOffsets(string text)
{
    var offsets = new List<int> { 0 };
    for (int i = 0; i < text.Length; i++)
    {
        if (text[i] == '\n') offsets.Add(i + 1);
    }
    return offsets.ToArray();
}

static int FindTagEnd(string text, int start)
{
    int i = start;
    bool inQuote = false;
    char quoteChar = '"';
    while (i < text.Length)
    {
        char c = text[i];
        if (inQuote)
        {
            if (c == quoteChar) inQuote = false;
        }
        else
        {
            if (c is '"' or '\'') { inQuote = true; quoteChar = c; }
            else if (c == '>') return i;
        }
        i++;
    }
    throw new InvalidOperationException($"未找到标签结束符（起始于偏移 {start}）");
}

sealed class FileStats
{
    public int TotalStyles;
    public int Injected;
    public int AlreadySet;
    public int NoFontFamilyProp;
    public int Unresolved;
    public List<string> UnresolvedDetails { get; } = new();
    public List<string> NoFontFamilyPropTypes { get; } = new();
}

sealed class StyleRecord
{
    public int StartOffset;      // '<' 的绝对偏移
    public bool IsEmpty;
    public Type? ResolvedType;
    public string ResolveError = "";
    public bool HasFontFamilySetter;
}

readonly record struct Edit(int Start, int End, string NewText);
