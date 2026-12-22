using System;
using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Mass.Domain.Value;
using Mass.WinUI.Helpers;
using Mass.WinUI.Localization;
using Mass.WinUI.Models;
using Mass.WinUI.Models.Messages;
using Mass.WinUI.Pages;
using Microsoft.UI.Xaml.Controls;

namespace Mass.WinUI.ViewModels;

public partial class MobileViewModel : ObservableObject
{
    private bool _isInternalUpdate;

    public MobileViewModel()
    {
        RentalGames = [];
        NetGames = [];
        SearchText = string.Empty;
        Initialize();
    }

    [NotifyPropertyChangedFor("HasSelectedGame")]
    [ObservableProperty]
    public partial MobileGameModel? SelectedGame { get; set; }


    public bool HasSelectedGame => SelectedGame != null;

    private ObservableCollection<ConfigValue>? SectionValue { get; set; }

    [ObservableProperty] public partial ObservableCollection<MobileGameModel> RentalGames { get; set; }


    public int CurrentDisplayPage
    {
        get;
        set
        {
            if (!_isInternalUpdate)
            {
                SearchText = string.Empty;
                SearchVisibility = value == 1;
                if (value == 0)
                    RefreshNetGamesCommand.Execute(null);
                else if (value == 1) RefreshRentalGamesCommand.Execute(null);
                SetProperty(ref field, value);
            }
            else
            {
                SetProperty(ref field, value);
            }
        }
    }

    [ObservableProperty] public partial ObservableCollection<MobileGameModel> NetGames { get; set; }

    [ObservableProperty] public partial string SearchText { get; set; }

    [ObservableProperty] public partial bool SearchVisibility { get; set; }


    [RelayCommand]
    public void LoadGameConfiguration(MobileGameModel gameModel)
    {
        App.Logger.Debug("Loading game configuration list.");
        SectionValue = ValueHelper.GetMobileValue(gameModel.Game);
    }

    [RelayCommand]
    private async Task SelectGame(MobileGameModel? gameModel)
    {
        if (gameModel == null) return;
        App.Logger.Debug("Selected game '{Name}'.", gameModel.Name);
        try
        {
            await gameModel.LoadDetailsAsync();
            SelectedGame = gameModel;
        }
        catch (Exception ex)
        {
            App.Logger.Error(ex, "Failed to load the game.");
            GrowlHelper.Error(LocalizationSource.Instance["Desktop_Error_LoadGamesFailed"], ex.Message);
            ClearSelectedService();
        }
    }

    [RelayCommand]
    private async Task StartProxy()
    {
        if (HadSelectedGame()) await SelectedGame.StartProxy();
    }

    [RelayCommand]
    private async Task LaunchGame()
    {
        if (!HadSelectedGame()) return;
        if (SectionValue?.FirstOrDefault(s => s is SectionValue && s.Id == "game") is SectionValue value)
            await SelectedGame.LaunchGame(value);
        else
            GrowlHelper.Error(LocalizationSource.Instance["Desktop_Error_GetGameConfigFailed"]);
    }

    [MemberNotNullWhen(true, "SelectedGame")]
    private bool HadSelectedGame()
    {
        if (SelectedGame == null)
        {
            GrowlHelper.Error(LocalizationSource.Instance["Common_Error_NoGameSelected"]);
            return false;
        }

        return true;
    }

    [RelayCommand]
    private void OpenGameResourceFolder()
    {
        if (HadSelectedGame()) SelectedGame.OpenGameResourceFolder();
    }

    [RelayCommand]
    private void ClearSelectedService()
    {
        if (!StartProxyCommand.IsRunning && !LaunchGameCommand.IsRunning)
            WeakReferenceMessenger.Default.Send(new NavigationMessage(typeof(Mobile)));
    }

    public void OnStackPanelLoaded(StackPanel panel)
    {
        if (SectionValue != null)
            ConfigValueRenderer.RenderToPanel(SectionValue, panel);
        else
            GrowlHelper.Error(LocalizationSource.Instance["Common_Error_EmptyConfig"]);
    }

    [RelayCommand]
    private async Task RefreshNetGames()
    {
        if (!Sessions.HadMobileLogin()) return;
        App.Logger.Debug("Refreshing mobile online games list.");
        var newItems = Enumerable.Range(0, 6).Select(_ => new MobileGameModel()).ToList();
        ObservableHelper.UpdateObservableCollection(NetGames, newItems);
        OnPropertyChanged("NetGames");
        SetDisplayPage(0);
        try
        {
            var games = await Sessions.MobileUser.GetNetGamesAsync();
            var newItems2 = games.Select(n => new MobileGameModel(n)).ToList();
            ObservableHelper.UpdateObservableCollection(NetGames, newItems2);
            OnPropertyChanged("NetGames");
            App.Logger.Debug("Loaded a total of {Count} mobile online games.", NetGames.Count);
        }
        catch (Exception ex)
        {
            App.Logger.Error(ex, "Failed to load the online games list.");
            GrowlHelper.Error(LocalizationSource.Instance["Desktop_Error_LoadNetGamesFailed"], ex.Message);
            ObservableHelper.UpdateObservableCollection(NetGames, []);
            OnPropertyChanged("NetGames");
        }
    }

    [RelayCommand]
    private async Task RefreshRentalGames()
    {
        if (!Sessions.HadMobileLogin()) return;
        App.Logger.Debug("Refreshing mobile rental games list.");
        ObservableHelper.UpdateObservableCollection(RentalGames,
            [.. Enumerable.Range(0, 6).Select(_ => new MobileGameModel())]);
        OnPropertyChanged("RentalGames");
        SetDisplayPage(1);
        try
        {
            var source = string.IsNullOrWhiteSpace(SearchText)
                ? await Sessions.MobileUser.GetRentalGamesAsync()
                : await Sessions.MobileUser.SearchRentalGamesAsync(SearchText);
            ObservableHelper.UpdateObservableCollection(RentalGames,
                [.. source.Select(game => new MobileGameModel(game))]);
            OnPropertyChanged("RentalGames");
            App.Logger.Debug("Loaded a total of {Count} mobile rental games.", RentalGames.Count);
        }
        catch (Exception ex)
        {
            App.Logger.Error(ex, "Failed to load mobile rental games list.");
            GrowlHelper.Error(LocalizationSource.Instance["Desktop_Error_LoadRentalGamesFailed"], ex.Message);
            ObservableHelper.UpdateObservableCollection(RentalGames, []);
            OnPropertyChanged("RentalGames");
        }
    }

    private void Initialize() => RefreshNetGamesCommand.Execute(null);

    private void SetDisplayPage(int page)
    {
        _isInternalUpdate = true;
        CurrentDisplayPage = page;
        _isInternalUpdate = false;
    }
}
