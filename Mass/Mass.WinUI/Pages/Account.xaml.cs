using Mass.WinUI.ViewModels;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;

namespace Mass.WinUI.Pages;

public sealed partial class Account : Page
{
    public Account()
    {
        InitializeComponent();
        NavigationCacheMode = NavigationCacheMode.Required;
    }

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        ((AccountViewModel)DataContext).OnNavigatedTo();
    }
}
