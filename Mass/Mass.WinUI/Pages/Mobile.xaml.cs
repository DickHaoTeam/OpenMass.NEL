using CommunityToolkit.Mvvm.Messaging;
using Mass.WinUI.Controls;
using Mass.WinUI.Models.Messages;
using Mass.WinUI.ViewModels;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Animation;

namespace Mass.WinUI.Pages;

public partial class Mobile : Page
{
    public Mobile()
    {
        InitializeComponent();
        DataContext = new MobileViewModel();
    }

    private void GameCardTapped(object sender, object e)
    {
        if (sender is MobileGameCard mobileGameCard && DataContext is MobileViewModel mobileViewModel)
        {
            ConnectedAnimationService.GetForCurrentView().PrepareToAnimate("gameImage", mobileGameCard.GameImage)
                .Configuration = new GravityConnectedAnimationConfiguration();
            mobileViewModel.LoadGameConfigurationCommand.Execute(mobileGameCard.GameModelData);
            mobileViewModel.SelectGameCommand.Execute(mobileGameCard.GameModelData);
            WeakReferenceMessenger.Default.Send(new NavigationMessage(typeof(MobileCharacter)));
        }
    }

    private void AutoSuggestBoxQuerySubmitted(object sender, object args)
    {
        if (DataContext is MobileViewModel { CurrentDisplayPage: 1 } mobileViewModel)
            mobileViewModel.RefreshRentalGamesCommand.Execute(null);
    }
}
