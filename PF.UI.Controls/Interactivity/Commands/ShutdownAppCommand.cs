using System;
using System.Windows;
using System.Windows.Input;

namespace PF.UI.Controls;

public class ShutdownAppCommand : ICommand
{
    public bool CanExecute(object parameter) => true;

    public void Execute(object parameter) => Application.Current.Shutdown();

    /// <summary>始终可执行，不会触发。</summary>
    public event EventHandler CanExecuteChanged { add { } remove { } }
}
