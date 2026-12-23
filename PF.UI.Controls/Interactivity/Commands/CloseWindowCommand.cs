using System;
using System.Windows;
using System.Windows.Input;

namespace PF.UI.Controls;

public class CloseWindowCommand : ICommand
{
    public bool CanExecute(object parameter) => true;

    public void Execute(object parameter)
    {
        if (parameter is DependencyObject dependencyObject)
        {
            if (Window.GetWindow(dependencyObject) is { } window)
            {
                window.Close();
            }
        }
    }

    /// <summary>始终可执行，不会触发。</summary>
    public event EventHandler CanExecuteChanged { add { } remove { } }
}
