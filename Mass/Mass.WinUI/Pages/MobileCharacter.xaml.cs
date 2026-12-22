using Mass.WinUI.ViewModels;
using Microsoft.UI.Xaml.Controls;

namespace Mass.WinUI.Pages;

public partial class MobileCharacter : CharacterPageBase
{
    public MobileCharacter()
    {
        InitializeComponent();
    }

    protected override Image HeroImage => TargetImage;

    private void StackPanelLoaded(object sender, object e)
    {
        if (DataContext is MobileViewModel mobileViewModel && sender is StackPanel panel)
            mobileViewModel.OnStackPanelLoaded(panel);
    }
}
