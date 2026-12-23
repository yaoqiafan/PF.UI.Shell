using System;
using System.Diagnostics;
using System.Windows.Input;

namespace PF.UI.Controls;

public class OpenLinkCommand : ICommand
{
    public bool CanExecute(object parameter) => true;

    public void Execute(object parameter)
    {
        if (parameter is string link)
        {
            link = link.Replace("&", "^&");
            try
            {
                Process.Start(new ProcessStartInfo("cmd", $"/c start {link}")
                {
                    UseShellExecute = false,
                    CreateNoWindow = true
                });
            }
            catch
            {
                // ignored
            }
        }
    }

    /// <summary>始终可执行，不会触发。</summary>
    public event EventHandler CanExecuteChanged { add { } remove { } }
}
