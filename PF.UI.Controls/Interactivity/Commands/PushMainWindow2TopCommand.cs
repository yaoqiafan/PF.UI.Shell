using PF.UI.Shared.Tools;
using System;
using System.Windows;
using System.Windows.Input;


namespace PF.UI.Controls;

public class PushMainWindow2TopCommand : ICommand
{
    public bool CanExecute(object parameter) => true;

    public void Execute(object parameter)
    {
        if (Application.Current.MainWindow != null && Application.Current.MainWindow.Visibility != Visibility.Visible)
        {
            Application.Current.MainWindow.Show();
            WindowHelper.SetWindowToForeground(Application.Current.MainWindow);
        }
    }

    /// <summary>始终可执行，不会触发。</summary>
    public event EventHandler CanExecuteChanged { add { } remove { } }
}
