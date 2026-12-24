using System;
using System.IO;
using System.Text;

namespace PF.UI.Controls;

/// <summary>
///     从内嵌的 PackIconData.bin 按图标种类读取路径字符串，只读用到的那一个，不载入整张表。
///     文件格式与生成方法见 tools\packicon\generate-packicon-data.ps1。
/// </summary>
internal static class PackIconDataSource
{
    private const string ResourceName = "PF.UI.Controls.PackIconData.bin";

    /// <summary>取路径字符串；种类超出范围或没有数据时返回 null。线程安全：每次使用独立的流。</summary>
    internal static string? Read(PackIconKind kind)
    {
        using var stream = typeof(PackIconDataSource).Assembly.GetManifestResourceStream(ResourceName)
                           ?? throw new InvalidOperationException($"程序集缺少内嵌资源 {ResourceName}");
        using var reader = new BinaryReader(stream, Encoding.ASCII);

        var count = reader.ReadInt32();
        var index = (int) kind;
        if (index < 0 || index >= count)
        {
            return null;
        }

        stream.Position = sizeof(int) * (1L + index);
        var start = reader.ReadInt32();
        var end = reader.ReadInt32();
        if (end <= start)
        {
            return null;
        }

        stream.Position = sizeof(int) * (2L + count) + start;
        return Encoding.ASCII.GetString(reader.ReadBytes(end - start));
    }
}