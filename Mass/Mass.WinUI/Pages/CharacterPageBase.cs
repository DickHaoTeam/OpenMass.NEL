using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Animation;
using Microsoft.UI.Xaml.Navigation;

namespace Mass.WinUI.Pages;

public abstract class CharacterPageBase : Page
{
    private bool _isImageAnimationHooked;

    protected abstract Image HeroImage { get; }

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        if (!_isImageAnimationHooked)
        {
            HeroImage.Loaded += OnHeroImageLoaded;
            _isImageAnimationHooked = true;
        }
    }

    private void OnHeroImageLoaded(object sender, object e) => ConnectedAnimationService.GetForCurrentView()
        .GetAnimation("gameImage")?.TryStart(HeroImage);

    protected override void OnNavigatingFrom(NavigatingCancelEventArgs e)
    {
        base.OnNavigatingFrom(e);
        if (e.NavigationMode == NavigationMode.Back)
            ConnectedAnimationService.GetForCurrentView().PrepareToAnimate("gameImageBack", HeroImage).Configuration =
                new GravityConnectedAnimationConfiguration();
    }

    protected override void OnNavigatedFrom(NavigationEventArgs e)
    {
        base.OnNavigatedFrom(e);
        if (_isImageAnimationHooked)
        {
            HeroImage.Loaded -= OnHeroImageLoaded;
            _isImageAnimationHooked = false;
        }
    }
}
