using System;
using System.Collections.Generic;
using System.Windows;
using PF.UI.Shared.Tools;

namespace PF.UI.Controls;

/// <summary>
///     第一次创建某类窗口时，把它的默认样式写进 Style 属性的元数据。
///     不能放在窗口的静态构造函数里：样式文件解析到 TargetType 是该窗口的样式时会触发静态构造函数，
///     这时回头去读同一个样式文件会让解析出错，后面的样式也跟着加载失败。
/// </summary>
internal static class WindowDefaultStyle
{
    private static readonly HashSet<Type> Ready = new();

    /// <summary>由实例字段的初始化器调用：它早于 FrameworkElement 的构造函数，默认样式在那里读取。</summary>
    public static bool Ensure(Type windowType, string styleKey)
    {
        lock (Ready)
        {
            if (!Ready.Contains(windowType))
            {
                var style = ResourceHelper.GetResourceInternal<Style>(styleKey);
                FrameworkElement.StyleProperty.OverrideMetadata(windowType, new FrameworkPropertyMetadata(style));
                Ready.Add(windowType);
            }
        }

        return true;
    }
}