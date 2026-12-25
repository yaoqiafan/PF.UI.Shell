using PF.UI.Shared.Data;
using System;
using System.IO;
using System.Reflection;
using System.Windows;

namespace PF.UI.Shared.Tools;

/// <summary>
///     资源帮助类
/// </summary>
public class ResourceHelper
{
    // 资源字典只能在创建它的线程上用：每个 UI 线程各存一份
    [ThreadStatic] private static ResourceDictionary _theme;

    /// <summary>
    ///     获取资源
    /// </summary>
    /// <param name="key"></param>
    /// <returns></returns>
    public static T GetResource<T>(string key)
    {
        if (Application.Current?.TryFindResource(key) is T resource)
        {
            return resource;
        }

        return default;
    }

    /// <summary>
    ///     取控件库自己用的资源：先找程序已载入的资源，找不到（没有 Application、不在 UI 线程、
    ///     程序没有合并主题）才单独载入一份主题。
    /// </summary>
    public static T GetResourceInternal<T>(string key)
    {
        // 应用资源属于 UI 线程，独立线程的窗口（启动屏等）不能用它的对象
        if (Application.Current is { } app && app.CheckAccess() && app.TryFindResource(key) is T appResource)
        {
            return appResource;
        }

        if (GetTheme()[key] is T resource)
        {
            return resource;
        }

        return default;
    }

    /// <summary>
    ///     获取皮肤
    /// </summary>
    public static ResourceDictionary GetSkin(Assembly assembly, string themePath, SkinType skin)
    {
        try
        {
            var uri = new Uri($"pack://application:,,,/{assembly.GetName().Name};component/{themePath}/Skin{skin}.xaml");
            return new ResourceDictionary
            {
                Source = uri
            };
        }
        catch
        {
            return new ResourceDictionary
            {
                Source = new Uri($"pack://application:,,,/{assembly.GetName().Name};component/{themePath}/Skin{SkinType.Default}.xaml")
            };
        }
    }

    /// <summary>
    ///     get HandyControl skin
    /// </summary>
    /// <param name="skin"></param>
    /// <returns></returns>
    public static ResourceDictionary GetSkin(SkinType skin) => new()
    {
        Source = new Uri($"pack://application:,,,/PF.UI.Resources;component/Colors/{skin}.xaml")
    };

    /// <summary>
    ///     get HandyControl theme
    /// </summary>
    public static ResourceDictionary GetTheme() => _theme ??= GetStandaloneTheme();

    public static ResourceDictionary GetStandaloneTheme()
    {
        return new()
        {
            Source = new Uri("pack://application:,,,/PF.UI.Resources;component/Themes/Default.xaml")
        };
    }



    public static void OpenSplashScreen(string path = "Images/Loading_Default.jpg")
    {
        try
        {
            
        }
        catch (Exception ex)
        {
            Console.WriteLine($"SplashScreen 错误: {ex.Message}");
        }
    }
}
