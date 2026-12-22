using Mass.WinUI.ViewModels;
using Microsoft.UI.Xaml.Controls;

namespace Mass.WinUI.Pages;

public sealed partial class DesktopCharacters : CharacterPageBase
{
    public DesktopCharacters()
    {
        InitializeComponent();
    }

    protected override Image HeroImage => TargetImage;

    private void StackPanelLoaded(object sender, object e)
    {
        if (DataContext is DesktopViewModel desktopViewModel && sender is StackPanel panel)
            desktopViewModel.OnStackPanelLoaded(panel);
    }
}
