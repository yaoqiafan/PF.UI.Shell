using System;
using System.Windows.Media;
using PF.UI.Shared.Data;

namespace PF.UI.Controls;

public class Screenshot
{
    /// <summary>
    ///     任意 Screenshot 实例截图完成时触发（静态事件，为兼容保留）。
    ///     页面或 ViewModel 订阅后必须在销毁时退订，否则订阅方无法回收；新代码请用实例事件 <see cref="Captured" />。
    /// </summary>
    public static event EventHandler<FunctionEventArgs<ImageSource>> Snapped;

    /// <summary>
    ///     本实例截图完成时触发。订阅方与 Screenshot 实例同生命周期，不会因忘记退订而泄漏。
    /// </summary>
    public event EventHandler<FunctionEventArgs<ImageSource>> Captured;

    public void Start() => new ScreenshotWindow(this).Show();

    public void OnSnapped(ImageSource source)
    {
        var args = new FunctionEventArgs<ImageSource>(source);
        Captured?.Invoke(this, args);
        Snapped?.Invoke(this, args);
    }
}
