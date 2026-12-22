using Windows.System;
using Mass.WinUI.ViewModels;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Navigation;

namespace Mass.WinUI.Pages;

public partial class Chat : Page
{
    public Chat()
    {
        InitializeComponent();
        NavigationCacheMode = NavigationCacheMode.Required;
    }

    private void MessageInputKeyDown(object sender, object e)
    {
        if (((KeyRoutedEventArgs)e).Key == VirtualKey.Enter)
        {
            ((KeyRoutedEventArgs)e).Handled = true;
            if (DataContext is ChatViewModel chatViewModel && chatViewModel.SendCommand.CanExecute(null))
                chatViewModel.SendCommand.Execute(null);
        }
    }
}
