using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Messaging;
using Mass.Application.Managers;
using Mass.Bedrock.Proxy;
using Mass.Bedrock.Proxy.Extensions;
using Mass.Common.Helpers;
using Mass.Domain.Desktop.ValueObjects;
using Mass.Domain.Mobile.Entities.NetGame;
using Mass.Domain.Mobile.Entities.RentalGame;
using Mass.Domain.Mobile.Interfaces;
using Mass.Domain.Value;
using Mass.Game.Launcher.Cpp;
using Mass.Game.Launcher.Extensions;
using Mass.WinUI.Enums;
using Mass.WinUI.Helpers;
using Mass.WinUI.Localization;
using Mass.WinUI.Managers;
using Mass.WinUI.Models.Messages;
using Mass.WinUI.Pages;

namespace Mass.WinUI.Models;

public partial class MobileGameModel(IMobileGame? game = null) : ObservableObject
{
    public readonly IMobileGame Game = game!;

    [ObservableProperty] public partial bool IsSkeleton { get; set; } = game == null;

    [ObservableProperty] public partial string Name { get; set; } = game?.Name ?? string.Empty;

    [ObservableProperty] public partial string Description { get; set; } = game?.Description ?? string.Empty;

    [ObservableProperty]
    public partial string ImageUrl { get; set; } = string.IsNullOrEmpty(game?.ImageUrl)
        ? ImageHelper.GetImageUrl(EnumGameVersion.V_CPP)
        : game.ImageUrl;

    [ObservableProperty]
    public partial string OnlinePlayers { get; set; } = game?.PlayerCount.ToString() ?? string.Empty;


    public bool IsRentalGame => Game is EntityRentalGameItem;

    public bool IsNotRentalGame => Game is not EntityRentalGameItem;

    public bool ShowPlayerCount => true;

    public string PlayerCountText
    {
        get
        {
            if (Game is not EntityRentalGameItem) return OnlinePlayers;
            return RentalPlayerCount;
        }
    }

    public bool HasRentalPassword
    {
        get
        {
            if (Game is EntityRentalGameItem entityRentalGameItem) return entityRentalGameItem.HasPassword;
            return false;
        }
    }

    public bool HasRentalMinLevel
    {
        get
        {
            if (Game is EntityRentalGameItem entityRentalGameItem) return entityRentalGameItem.MinLevel > 0;
            return false;
        }
    }

    public string RentalMinLevel
    {
        get
        {
            if (!(Game is EntityRentalGameItem { MinLevel: var minLevel })) return string.Empty;
            return minLevel.ToString();
        }
    }

    public string RentalPlayerCount
    {
        get
        {
            if (Game is not EntityRentalGameItem entityRentalGameItem) return string.Empty;
            return $"{entityRentalGameItem.PlayerCount}/{entityRentalGameItem.MaxPlayerCount}";
        }
    }

    [ObservableProperty]
    public partial string Version { get; set; } =
        game == null ? string.Empty : LocalizationSource.Instance["Mobile_Label_BedrockVersion"];

    [ObservableProperty] public partial string Author { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string BackgroundImageUrl { get; set; } =
        "ms-appx:///resources/images/background/login-background.png";


    public async Task LoadDetailsAsync()
    {
        if (!Sessions.HadMobileLogin()) return;
        if (Game is EntityNetGameItem)
        {
            var entityNetGameDetails = await Sessions.MobileUser.GetNetGameDetailsAsync(Game.EntityId);
            Author = entityNetGameDetails.DeveloperName;
            var text = entityNetGameDetails.PictureUrls.FirstOrDefault();
            if (text != null) BackgroundImageUrl = text;
        }
        else if (Game is EntityRentalGameItem entityRentalGameItem)
        {
            Author = LocalizationSource.Instance["Desktop_Section_RentalGames"];
            if (!string.IsNullOrWhiteSpace(entityRentalGameItem.ImageUrl))
                BackgroundImageUrl = entityRentalGameItem.ImageUrl;
        }
    }

    public async Task LaunchGame(SectionValue value)
    {
        if (!Sessions.HadMobileLogin()) return;
        var entityId = Game.EntityId;
        var name = Sessions.MobileUser.UserDetail?.Name ?? string.Empty;
        if (!GameInstanceManager.IsStarted(entityId, name))
        {
            App.Logger.Debug("Attempting to start game '{Name}'.", name);
            CppGame cppGame;
            try
            {
                if (Game is EntityNetGameItem entityNetGameItem)
                {
                    cppGame = await Sessions.MobileUser.StartNetCppGameAsync(entityNetGameItem.EntityId, name, value);
                }
                else
                {
                    if (Game is not EntityRentalGameItem rentalGame)
                    {
                        GrowlHelper.Error(LocalizationSource.Instance["Common_Error_GameNotSupported"]);
                        return;
                    }

                    string? password = null;
                    if (rentalGame.HasPassword)
                    {
                        (bool, string) tuple = await DialogHelper.ShowInputDialogAsync(
                            LocalizationSource.Instance["Desktop_Dialog_PasswordTitle"],
                            LocalizationSource.Instance["Desktop_Dialog_PasswordMessage"]);
                        if (!tuple.Item1) return;
                        password = tuple.Item2;
                    }

                    cppGame = await Sessions.MobileUser.StartRentalCppGameAsync(rentalGame.EntityId, name, password,
                        value);
                }
            }
            catch (Exception ex)
            {
                App.Logger.Error(ex, "Failed to start the proxy service.");
                GrowlHelper.Error(LocalizationSource.Instance["Desktop_Error_StartProxyFailed"], ex.Message);
                return;
            }

            cppGame.Title = Name;
            cppGame.ImageUrl = ImageUrl;
            App.Logger.Information("Game started launch.");
            GrowlHelper.Success(LocalizationSource.Instance["Desktop_Message_GameStarted"]);
            var autoNavigateToInstanceAfterLaunch = SettingsManager.Instance.AutoNavigateToInstanceAfterLaunch;
            if ((uint)(autoNavigateToInstanceAfterLaunch - 2) <= 1u)
                WeakReferenceMessenger.Default.Send(new NavigationMessage(typeof(Instance)));
        }
        else
        {
            GrowlHelper.Warning(LocalizationSource.Instance["Common_Warning_CharacterAlreadyStarted"]);
        }
    }

    public async Task StartProxy()
    {
        if (!Sessions.HadMobileLogin()) return;
        var entityId = Game.EntityId;
        var name = Sessions.MobileUser.UserDetail?.Name ?? string.Empty;
        if (!GameInstanceManager.IsStarted(entityId, name))
        {
            App.Logger.Debug("Attempting to start mobile proxy '{Name}'.", Name);
            BedrockProxy bedrockProxy;
            try
            {
                if (Game is EntityNetGameItem entityNetGameItem)
                {
                    bedrockProxy = await Sessions.MobileUser.StartNetGameProxyAsync(entityNetGameItem);
                }
                else
                {
                    if (Game is not EntityRentalGameItem rentalGame)
                    {
                        GrowlHelper.Error(LocalizationSource.Instance["Desktop_Error_ProxyNotSupported"]);
                        return;
                    }

                    string? password = null;
                    if (rentalGame.HasPassword)
                    {
                        (bool, string) tuple = await DialogHelper.ShowInputDialogAsync(
                            LocalizationSource.Instance["Desktop_Dialog_PasswordTitle"],
                            LocalizationSource.Instance["Desktop_Dialog_PasswordMessage"]);
                        if (!tuple.Item1) return;
                        password = tuple.Item2;
                    }

                    bedrockProxy = await Sessions.MobileUser.StartRentalGameProxyAsync(rentalGame, password);
                }
            }
            catch (Exception ex)
            {
                App.Logger.Error(ex, "Failed to start the mobile proxy.");
                GrowlHelper.Error(LocalizationSource.Instance["Desktop_Error_StartProxyFailed"], ex.Message);
                return;
            }

            bedrockProxy.Title = Name;
            bedrockProxy.ImageUrl = ImageUrl;
            GrowlHelper.Success(LocalizationSource.Instance["Desktop_Message_ProxyStarted"],
                $"127.0.0.1:{bedrockProxy.ProxyPort}");
            var autoNavigateToInstanceAfterLaunch = SettingsManager.Instance.AutoNavigateToInstanceAfterLaunch;
            if (autoNavigateToInstanceAfterLaunch == EnumAutoNavigateToInstanceAfterLaunchType.Proxy ||
                autoNavigateToInstanceAfterLaunch == EnumAutoNavigateToInstanceAfterLaunchType.Both)
                WeakReferenceMessenger.Default.Send(new NavigationMessage(typeof(Instance)));
        }
        else
        {
            GrowlHelper.Warning(LocalizationSource.Instance["Common_Warning_CharacterAlreadyStarted"]);
        }
    }

    public void OpenGameResourceFolder()
    {
        var text = Path.Combine(Directory.GetCurrentDirectory(), "data", "game", "bedrock", "x64_mc");
        DirectoryHelper.Create(text);
        ProcessHelper.OpenDirectory(text);
    }
}
