using System;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using DevWinUI;
using Mass.Application.Desktop;
using Mass.Application.Desktop.Extensions;
using Mass.Application.Services;
using Mass.Domain.Desktop.Interfaces;
using Mass.Domain.Desktop.Models;
using Mass.Domain.Desktop.ValueObjects;
using Mass.Domain.Value;
using Mass.WinUI.Helpers;
using Mass.WinUI.Localization;
using Mass.WinUI.Managers;
using Mass.WinUI.Models;
using Mass.WinUI.Models.Messages;
using Mass.WinUI.Pages;
using Matrix.Core.Java;
using Microsoft.UI.Xaml.Controls;

namespace Mass.WinUI.ViewModels;

public partial class DesktopViewModel : ObservableObject, IDisposable
{
    private readonly bool _suppressSkinAllChanged;

    public DesktopViewModel()
    {
        _suppressSkinAllChanged = true;
        LanGames = [];
        LanGamesEmptyText = string.Empty;
        NetGames = [];
        LikeNetGames = [];
        FourLikeNetGames = [];
        NetGamesEmptyText = string.Empty;
        LikeNetGamesEmptyText = string.Empty;
        RentalGames = [];
        RentalGamesEmptyText = string.Empty;
        Skins = [];
        SkinEmptyText = string.Empty;
        SkinAllSelected = true;
        PagesOfSkins = 1;
        SearchText = string.Empty;
        LastSearchText = string.Empty;
        _suppressSkinAllChanged = false;
        Initialize();
    }


    public string SelectedShadowJavaGameTypeText
    {
        get
        {
            var key = SettingsManager.Instance.ShadowJavaGameType switch
            {
                ShadowJavaGameType.EnderClient => "DesktopCharacters_Button_LaunchHeadlessShadowClient",
                ShadowJavaGameType.EchoClientV2 or ShadowJavaGameType.EchoClient =>
                    "DesktopCharacters_Button_LaunchHeadlessShadowClient",
                ShadowJavaGameType.ShadowClientV2 => "DesktopCharacters_Button_LaunchShadowClientV2",
                _ => "DesktopCharacters_Button_LaunchShadowClientV1"
            };
            return LocalizationSource.Instance[key];
        }
    }

    private ObservableCollection<ConfigValue>? SectionValue { get; set; }

    public bool IsShadowClientEnabled => MassService.Instance.Version?.ShadowClientEnabled ?? true;

    public bool IsShadowClientMaintenance => !(MassService.Instance.Version?.ShadowClientEnabled ?? true);

    public bool IsEnderClientEnabled => MassService.Instance.Version?.HeadlessShadowClientEnabled ?? true;

    public bool IsEnderClientMaintenance => !(MassService.Instance.Version?.HeadlessShadowClientEnabled ?? true);

    public bool IsEchoClientEnabled => MassService.Instance.Version?.EchoClientEnabled ?? true;

    public bool IsEchoClientMaintenance => !(MassService.Instance.Version?.EchoClientEnabled ?? true);

    [ObservableProperty]
    [NotifyPropertyChangedFor("HasSelectedGame")]
    public partial DesktopGameModel? SelectedGame { get; set; }


    public bool HasSelectedGame => SelectedGame != null;

    [ObservableProperty] public partial ObservableCollection<DesktopGameModel> LanGames { get; set; }

    [ObservableProperty] public partial string LanGamesEmptyText { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor("LikeNetGames")]
    [NotifyPropertyChangedFor("FourLikeNetGames")]
    public partial ObservableCollection<DesktopGameModel> NetGames { get; set; }

    [ObservableProperty] public partial ObservableCollection<DesktopGameModel> LikeNetGames { get; set; }

    [ObservableProperty] public partial ObservableCollection<DesktopGameModel> FourLikeNetGames { get; set; }

    [ObservableProperty] public partial string NetGamesEmptyText { get; set; }

    [ObservableProperty] public partial string LikeNetGamesEmptyText { get; set; }

    [ObservableProperty] public partial ObservableCollection<DesktopGameModel> RentalGames { get; set; }

    [ObservableProperty] public partial string RentalGamesEmptyText { get; set; }

    [ObservableProperty] public partial ObservableCollection<DesktopSkinModel> Skins { get; set; }

    [ObservableProperty] public partial string SkinEmptyText { get; set; }

    [ObservableProperty] public partial int CurrentSkinPage { get; set; }


    public bool SkinOwnedSelected
    {
        get => !SkinAllSelected;
        set => SkinAllSelected = !value;
    }

    [NotifyPropertyChangedFor("SkinOwnedSelected")]
    [ObservableProperty]
    public partial bool SkinAllSelected { get; set; }

    [ObservableProperty] public partial DesktopSkinModel? SelectedSkin { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor("HasSkins")]
    public partial int PagesOfSkins { get; set; }


    public bool HasSkins => PagesOfSkins > 0;

    [ObservableProperty] public partial int SelectedPageOfSkin { get; set; }


    public int CurrentDisplayPage
    {
        get;
        set
        {
            SearchVisibility = false;
            var lastSearchText = SearchText = "";
            LastSearchText = lastSearchText;
            switch (value)
            {
                case 0:
                case 1:
                case 2:
                    RefreshNetGamesCommand.Execute(null);
                    break;
                case 3:
                    RefreshRentalGameCommand.Execute(null);
                    break;
                case 4:
                    RefreshLanGameCommand.Execute(null);
                    break;
                case 5:
                    RefreshSkinCommand.Execute(null);
                    break;
            }

            SetProperty(ref field, value);
        }
    }

    [ObservableProperty] public partial string SearchText { get; set; }

    [ObservableProperty] public partial string LastSearchText { get; set; }

    [ObservableProperty] public partial bool SearchVisibility { get; set; }

    public void Dispose()
    {
        Clear();
        GC.SuppressFinalize(this);
    }


    [RelayCommand]
    private async Task AddCharacter()
    {
        if (!HadSelectedGame()) return;
        var (flag, name) = await DialogHelper.ShowInputDialogAsync(
            LocalizationSource.Instance["DesktopCharacters_Dialog_AddTitle"],
            LocalizationSource.Instance["DesktopCharacters_Dialog_AddMessage"]);
        if (flag) await SelectedGame.AddCharacter(name);
    }

    [RelayCommand]
    private async Task AddRandomCharacter()
    {
        if (HadSelectedGame()) await SelectedGame.AddRandomCharacter();
    }

    [RelayCommand]
    private async Task StartProxy()
    {
        if (HadSelectedGame())
        {
            var sectionValue =
                SectionValue?.FirstOrDefault(s => s is SectionValue && s.Id == "protocol") as SectionValue;
            await SelectedGame.StartProxy(sectionValue);
        }
    }

    [RelayCommand]
    private async Task LaunchGame()
    {
        if (!HadSelectedGame()) return;
        if (SectionValue?.FirstOrDefault(s => s is SectionValue && s.Id == "game") is SectionValue gameValue)
        {
            var proxyValue = SectionValue?.FirstOrDefault(s => s is SectionValue && s.Id == "protocol") as SectionValue;
            await SelectedGame.LaunchGame(gameValue, proxyValue);
        }
        else
        {
            GrowlHelper.Error(LocalizationSource.Instance["Desktop_Error_GetGameConfigFailed"]);
        }
    }

    [RelayCommand]
    private async Task OpenGameResourceFolder()
    {
        if (HadSelectedGame()) await SelectedGame.OpenGameResourceFolder();
    }

    [RelayCommand(CanExecute = "GetCanLaunchShadowClient")]
    private async Task LaunchShadowClient()
    {
        if (!HadSelectedGame()) return;
        var sectionValue = SectionValue?.FirstOrDefault(s => s is SectionValue && s.Id == "protocol") as SectionValue;
        var shadowJavaGameType = SettingsManager.Instance.ShadowJavaGameType;
        if ((uint)(shadowJavaGameType - 4) <= 1u)
        {
            shadowJavaGameType = ShadowJavaGameType.EnderClient;
            SetShadowJavaGameType(shadowJavaGameType);
        }

        if (!Enum.IsDefined(shadowJavaGameType) || shadowJavaGameType == ShadowJavaGameType.None)
        {
            shadowJavaGameType = ShadowJavaGameType.ShadowClient;
            SetShadowJavaGameType(shadowJavaGameType);
        }

        await SelectedGame.LaunchShadowClient(sectionValue, shadowJavaGameType);
    }

    private bool GetCanLaunchShadowClient()
        => IsShadowClientEnabled;

    [RelayCommand(CanExecute = "GetCanLaunchShadowClient")]
    private async Task LaunchShadowClientV2()
    {
        if (HadSelectedGame())
        {
            var sectionValue =
                SectionValue?.FirstOrDefault(s => s is SectionValue && s.Id == "protocol") as SectionValue;
            await SelectedGame.LaunchShadowClient(sectionValue, ShadowJavaGameType.ShadowClientV2);
        }
    }

    [RelayCommand(CanExecute = "GetCanLaunchEnderClient")]
    private async Task LaunchHeadlessShadowClient()
    {
        if (HadSelectedGame())
        {
            var sectionValue =
                SectionValue?.FirstOrDefault(s => s is SectionValue && s.Id == "protocol") as SectionValue;
            await SelectedGame.LaunchShadowClient(sectionValue, ShadowJavaGameType.EnderClient);
        }
    }

    private bool GetCanLaunchEnderClient()
        => IsEnderClientEnabled;

    [RelayCommand]
    private void SelectShadowClientV1() => SetShadowJavaGameType(ShadowJavaGameType.ShadowClient);

    [RelayCommand]
    private void SelectShadowClientV2() => SetShadowJavaGameType(ShadowJavaGameType.ShadowClientV2);

    [RelayCommand]
    private void SelectEnderClient() => SetShadowJavaGameType(ShadowJavaGameType.EnderClient);

    private void SetShadowJavaGameType(ShadowJavaGameType type)
    {
        SettingsManager.Instance.ShadowJavaGameType = type;
        SettingsManager.Save();
        OnPropertyChanged("SelectedShadowJavaGameTypeText");
    }

    public void OnStackPanelLoaded(StackPanel panel)
    {
        if (SectionValue != null)
            ConfigValueRenderer.RenderToPanel(SectionValue, panel);
        else
            GrowlHelper.Error(LocalizationSource.Instance["Common_Error_EmptyConfig"]);
    }

    [MemberNotNullWhen(true, "SelectedGame")]
    private bool HadSelectedGame()
    {
        if (SelectedGame != null) return true;
        GrowlHelper.Error(LocalizationSource.Instance["Common_Error_NoGameSelected"]);
        return false;
    }

    [RelayCommand]
    private void ClearSelectedService()
    {
        if (!StartProxyCommand.IsRunning && !LaunchGameCommand.IsRunning)
            WeakReferenceMessenger.Default.Send(new NavigationMessage(typeof(Desktop)));
    }

    [RelayCommand]
    public void LoadGameConfiguration(DesktopGameModel gameModel)
    {
        App.Logger.Debug("Loading game configuration list.");
        SectionValue = ValueHelper.GetDesktopValue(gameModel.Game);
    }

    [RelayCommand]
    public async Task SelectGame(DesktopGameModel gameModel)
    {
        if (Sessions.HadDesktopLogin())
        {
            App.Logger.Debug("Selected game '{Name}'.", gameModel.Name);
            try
            {
                SelectedGame = gameModel;
                await gameModel.LoadDetailsAsync();
                await gameModel.RefreshCharactersAsync();
            }
            catch (Exception ex)
            {
                App.Logger.Error(ex, "Failed to load the game.");
                GrowlHelper.Error(LocalizationSource.Instance["Desktop_Error_LoadGamesFailed"], ex.Message);
                ClearSelectedService();
            }
        }
    }

    [RelayCommand]
    public async Task RefreshGame()
    {
        switch (CurrentDisplayPage)
        {
            case 4:
                await RefreshLanGameCommand.ExecuteAsync(null);
                break;
            case 3:
                await RefreshRentalGameCommand.ExecuteAsync(null);
                break;
        }
    }

    [RelayCommand]
    private async Task RefreshLanGame()
    {
        App.Logger.Debug("Refreshing desktop lan games list.");
        var newItems = (from _ in Enumerable.Range(0, 11)
                        select new DesktopGameModel()).ToList();
        ObservableHelper.UpdateObservableCollection(LanGames, newItems);
        OnPropertyChanged("LanGames");
        try
        {
            var result = string.IsNullOrWhiteSpace(SearchText)
                ? await NeteaseDesktop.Instance.GetRelatedLanGameRooms()
                : await NeteaseDesktop.Instance.SearchLanGameRoom(SearchText);
            var newItems2 = result.Select(l => new DesktopGameModel(l)).ToList();
            ObservableHelper.UpdateObservableCollection(LanGames, newItems2);
            OnPropertyChanged("LanGames");
            App.Logger.Debug("Loaded a total of {Count} desktop lan games.", LanGames.Count);
        }
        catch (Exception ex)
        {
            App.Logger.Error(ex, "Failed to load the lan games list.");
            GrowlHelper.Error(LocalizationSource.Instance["Desktop_Error_LoadLanGamesFailed"], ex.Message);
            ObservableHelper.UpdateObservableCollection(LanGames, []);
            OnPropertyChanged("LanGames");
        }

        if (LanGames.Count == 0)
            LanGamesEmptyText = string.IsNullOrEmpty(SearchText)
                ? LocalizationSource.Instance["Desktop_Empty_LanGames"]
                : string.Format(LocalizationSource.Instance["Desktop_Empty_LanGamesSearch"], SearchText);
        SearchVisibility = true;
    }

    [RelayCommand]
    private async Task RefreshNetGames()
    {
        if (!Sessions.HadDesktopLogin()) return;
        App.Logger.Debug("Refreshing desktop online games list.");
        var newItems = (from _ in Enumerable.Range(0, 8)
                        select new DesktopGameModel()).ToList();
        var newItems2 = (from _ in Enumerable.Range(0, 4)
                         select new DesktopGameModel()).ToList();
        ObservableHelper.UpdateObservableCollection(NetGames, newItems);
        ObservableHelper.UpdateObservableCollection(LikeNetGames, newItems2);
        ObservableHelper.UpdateObservableCollection(FourLikeNetGames, newItems2);
        OnPropertyChanged("NetGames");
        OnPropertyChanged("LikeNetGames");
        OnPropertyChanged("FourLikeNetGames");
        try
        {
            var notSupportGames = new EnumGameVersion[2]
            {
                EnumGameVersion.V_CPP,
                EnumGameVersion.V_RTX
            };
            var result = await Sessions.DesktopUser.GetNetGamesAsync();
            result = [.. result.Where(n => !Enumerable.Contains(notSupportGames, n.GameVersion))];
            if (!string.IsNullOrEmpty(SearchText))
                result =
                [
                    .. result.Where(n =>
                        n.Name.Contains(SearchText) || n.EntityId.Contains(SearchText) ||
                        n.GameVersion.GetVersionName().Contains(SearchText) || n.Description.Contains(SearchText))
                ];
            var source = result.Select(n => new DesktopGameModel(n));
            ObservableHelper.UpdateObservableCollection(NetGames, [.. source]);
            OnPropertyChanged("NetGames");
            App.Logger.Debug("Loaded a total of {Count} desktop online games.", NetGames.Count);
            UpdateLikeNetGames();
        }
        catch (Exception ex)
        {
            App.Logger.Error(ex, "Failed to load the online games list.");
            GrowlHelper.Error(LocalizationSource.Instance["Desktop_Error_LoadNetGamesFailed"], ex.Message);
            ObservableHelper.UpdateObservableCollection(NetGames, []);
            ObservableHelper.UpdateObservableCollection(LikeNetGames, []);
            ObservableHelper.UpdateObservableCollection(FourLikeNetGames, []);
            OnPropertyChanged("NetGames");
            OnPropertyChanged("LikeNetGames");
            OnPropertyChanged("FourLikeNetGames");
        }

        if (NetGames.Count == 0)
            NetGamesEmptyText = string.IsNullOrEmpty(SearchText)
                ? LocalizationSource.Instance["Desktop_Empty_NetGames"]
                : string.Format(LocalizationSource.Instance["Desktop_Empty_NetGamesSearch"], SearchText);
        SearchVisibility = true;
    }

    private void UpdateLikeNetGames(bool save = false)
    {
        App.Logger.Debug("Refreshing desktop favorite games list.");
        var list = SettingsManager.Instance.DesktopLikes.Select(id =>
        {
            var id2 = id;
            return NetGames.FirstOrDefault(g => g.Game.EntityId == id2);
        }).OfType<DesktopGameModel>().ToList();
        ObservableHelper.UpdateObservableCollection(LikeNetGames, list);
        ObservableHelper.UpdateObservableCollection(FourLikeNetGames, [.. list.Take(4)]);
        OnPropertyChanged("LikeNetGames");
        OnPropertyChanged("FourLikeNetGames");
        if (LikeNetGames.Count == 0)
            LikeNetGamesEmptyText = string.IsNullOrEmpty(SearchText)
                ? LocalizationSource.Instance["Desktop_Empty_Favorites"]
                : string.Format(LocalizationSource.Instance["Desktop_Empty_FavoritesSearch"], SearchText);
        App.Logger.Debug("Loaded a total of {Count} desktop favorite games.", LikeNetGames.Count);
        if (save) SettingsManager.Save();
    }

    private void NetGamesCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.NewItems != null)
            foreach (DesktopGameModel newItem in e.NewItems)
                newItem.PropertyChanged += ItemPropertyChanged;

        if (e.OldItems == null) return;
        foreach (DesktopGameModel oldItem in e.OldItems) oldItem.PropertyChanged -= ItemPropertyChanged;
    }

    private void ItemPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == "IsLiked") UpdateLikeNetGames(true);
    }

    [RelayCommand]
    private async Task RefreshRentalGame()
    {
        App.Logger.Debug("Refreshing desktop rental games list.");
        var newItems = (from _ in Enumerable.Range(0, 10)
                        select new DesktopGameModel()).ToList();
        ObservableHelper.UpdateObservableCollection(RentalGames, newItems);
        OnPropertyChanged("RentalGames");
        try
        {
            var result = await Sessions.DesktopUser!.GetRentalGamesAsync(SearchText);
            var newItems2 = (from r in result
                             select new DesktopGameModel(r)).ToList();
            ObservableHelper.UpdateObservableCollection(RentalGames, newItems2);
            OnPropertyChanged("RentalGames");
            App.Logger.Debug("Loaded a total of {Count} desktop rental games.", RentalGames.Count);
        }
        catch (Exception ex)
        {
            App.Logger.Error(ex, "Failed to load the rental games list.");
            GrowlHelper.Error(LocalizationSource.Instance["Desktop_Error_LoadRentalGamesFailed"], ex.Message);
            ObservableHelper.UpdateObservableCollection(RentalGames, []);
            OnPropertyChanged("RentalGames");
        }

        if (RentalGames.Count == 0)
            RentalGamesEmptyText = string.IsNullOrEmpty(SearchText)
                ? LocalizationSource.Instance["Desktop_Empty_RentalGames"]
                : string.Format(LocalizationSource.Instance["Desktop_Empty_RentalGamesSearch"], SearchText);
        SearchVisibility = true;
    }

    [RelayCommand]
    private async Task RefreshSkin()
    {
        App.Logger.Debug("Refreshing desktop skins list, page {Page}.", SelectedPageOfSkin);
        SelectedSkin = null;
        try
        {
            if (LastSearchText != SearchText) SelectedPageOfSkin = 0;
            var currentSelect = SelectedPageOfSkin;
            PageModel<IDesktopSkin> pageModel;
            if (CurrentSkinPage != 0)
                pageModel = await Sessions.DesktopUser!.GetOwnedSkinsAsync(currentSelect + 1);
            else if (!string.IsNullOrEmpty(SearchText))
                pageModel = await Sessions.DesktopUser!.SearchSkinAsync(SearchText, currentSelect + 1);
            else
                pageModel = await Sessions.DesktopUser!.GetSkinsAsync(currentSelect + 1);
            var newItems = pageModel.Items.Select(n => new DesktopSkinModel(n));
            Skins.Clear();
            Skins.AddRange(newItems);
            if (currentSelect > pageModel.TotalPage) SelectedPageOfSkin = pageModel.TotalPage;
            PagesOfSkins = pageModel.TotalPage;
            App.Logger.Debug("Loaded {Count} desktop skins across {PageCount} pages.", Skins.Count, PagesOfSkins);
        }
        catch (Exception ex)
        {
            App.Logger.Error(ex, "Failed to load the skins list.");
            GrowlHelper.Error(LocalizationSource.Instance["Desktop_Error_LoadSkinsFailed"], ex.Message);
            Skins.Clear();
        }

        OnPropertyChanged("Skins");
        if (Skins.Count == 0)
        {
            string skinEmptyText;
            if (SkinAllSelected)
                skinEmptyText = string.IsNullOrEmpty(SearchText)
                    ? LocalizationSource.Instance["Desktop_Empty_Skins"]
                    : string.Format(LocalizationSource.Instance["Desktop_Empty_SkinsSearch"], SearchText);
            else
                skinEmptyText = LocalizationSource.Instance["Desktop_Empty_SkinsOwned"];
            SkinEmptyText = skinEmptyText;
        }

        SearchVisibility = CurrentSkinPage == 0;
    }

    [RelayCommand]
    public async Task SelectSkin(DesktopSkinModel skinModel)
    {
        App.Logger.Debug("Selected skin '{Name}'.", skinModel.Name);
        SelectedSkin = skinModel;
        await skinModel.LoadImageAsync();
    }

    [RelayCommand]
    public async Task SetSkin(DesktopSkinModel? skinModel)
    {
        if (skinModel != null) await skinModel.SetAsync();
    }

    private void Initialize()
    {
        NetGames.CollectionChanged += NetGamesCollectionChanged;
        RefreshNetGamesCommand.Execute(null);
    }

    private void Clear() => NetGames.CollectionChanged -= NetGamesCollectionChanged;

    [RelayCommand]
    public void OnSearch(AutoSuggestBoxQuerySubmittedEventArgs args)
    {
        switch (CurrentDisplayPage)
        {
            case 4:
                RefreshLanGameCommand.Execute(null);
                break;
            case 0:
            case 1:
            case 2:
                RefreshNetGamesCommand.Execute(null);
                break;
            case 5:
                RefreshSkinCommand.Execute(null);
                break;
            case 3:
                RefreshRentalGameCommand.Execute(null);
                break;
        }

        LastSearchText = SearchText;
    }

    partial void OnSkinAllSelectedChanged(bool oldValue, bool newValue)
    {
        if (_suppressSkinAllChanged) return;
        CurrentSkinPage = !newValue ? 1 : 0;
        RefreshSkinCommand.Execute(null);
    }

    partial void OnSelectedPageOfSkinChanged(int oldValue, int newValue) => RefreshSkinCommand.Execute(null);
}
