using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Messaging;
using Mass.Application.Desktop;
using Mass.Application.Desktop.Extensions;
using Mass.Application.Desktop.Models;
using Mass.Application.Exceptions;
using Mass.Application.Helpers;
using Mass.Application.Managers;
using Mass.Domain.Desktop.Entities.LanGame;
using Mass.Domain.Desktop.Entities.NetGame;
using Mass.Domain.Desktop.Entities.RentalGame;
using Mass.Domain.Desktop.Interfaces;
using Mass.Domain.Desktop.ValueObjects;
using Mass.Domain.Value;
using Mass.Game.Launcher.Extensions;
using Mass.Game.Launcher.Java;
using Mass.Game.Proxy;
using Mass.Game.Proxy.Extensions;
using Mass.WinUI.Enums;
using Mass.WinUI.Helpers;
using Mass.WinUI.Localization;
using Mass.WinUI.Managers;
using Mass.WinUI.Models.Messages;
using Mass.WinUI.Pages;
using Matrix.Core.Extensions;
using Matrix.Core.Java;

namespace Mass.WinUI.Models;

public partial class DesktopGameModel : ObservableObject, ICloneable
{
    private static bool _shadowClientLaunchPending;

    private readonly IDesktopGame? _game;

    private readonly bool _suppressIsLikedChanged;

    public DesktopGameModel(IDesktopGame? game = null)
    {
        _game = game;
        IsSkeleton = _game == null;
        var desktopGame = _game;
        CanProxy = desktopGame != null && desktopGame.GameType != EnumGameType.LanGame;
        desktopGame = _game;
        ShowMaxPlayer = desktopGame != null && (uint)(desktopGame.GameType - 8) <= 1u;
        Name = _game?.Name ?? string.Empty;
        OnlinePlayers = _game?.PlayerCount ?? 0;
        MaxPlayers = _game?.MaxCount ?? 0;
        Author = _game?.Author ?? string.Empty;
        Description = _game?.Description ?? string.Empty;
        Version = _game?.GameVersion.GetVersionName() ?? string.Empty;
        ImageUrl = _game == null ? string.Empty : GetImageUrl(_game);
        Characters = [];
        BackgroundImageUrl = "ms-appx:///resources/images/background/login-background.png";
        Game = _game!;
        _suppressIsLikedChanged = true;
        try
        {
            IsLiked = _game != null && SettingsManager.Instance.DesktopLikes.Contains(_game.EntityId);
        }
        finally
        {
            _suppressIsLikedChanged = false;
        }
    }

    [ObservableProperty] public partial bool IsSkeleton { get; set; }

    [ObservableProperty] public partial bool CanProxy { get; set; }

    [ObservableProperty] public partial bool ShowMaxPlayer { get; set; }


    public bool IsRentalGame => _game is EntityRentalGameItem;

    public bool HasRentalPassword
    {
        get
        {
            if (_game is EntityRentalGameItem entityRentalGameItem) return entityRentalGameItem.HasPassword;
            return false;
        }
    }

    public bool ShowPlayerCount => true;

    public string PlayerCountText
    {
        get
        {
            if (ShowMaxPlayer) return $"{OnlinePlayers}/{MaxPlayers}";
            return OnlinePlayers.ToString();
        }
    }

    public bool HasRentalMinLevel
    {
        get
        {
            if (_game is EntityRentalGameItem entityRentalGameItem)
            {
                var minLevel = entityRentalGameItem.MinLevel;
                if (minLevel != null && minLevel.Length > 0) return entityRentalGameItem.MinLevel != "0";
            }

            return false;
        }
    }

    public string RentalMinLevel
    {
        get
        {
            if (_game is not EntityRentalGameItem entityRentalGameItem) return string.Empty;
            return entityRentalGameItem.MinLevel;
        }
    }

    [ObservableProperty] public partial string Name { get; set; }

    [ObservableProperty] public partial int OnlinePlayers { get; set; }

    [ObservableProperty] public partial int MaxPlayers { get; set; }

    [ObservableProperty] public partial string Author { get; set; }

    [ObservableProperty] public partial string Description { get; set; }

    [ObservableProperty] public partial string Version { get; set; }

    [ObservableProperty] public partial string ImageUrl { get; set; }

    [ObservableProperty] public partial ObservableCollection<DesktopGameCharacterModel> Characters { get; set; }


    public DesktopGameCharacterModel? SelectedCharacter => Characters.FirstOrDefault(c => c.IsSelected);

    [ObservableProperty] public partial string BackgroundImageUrl { get; set; }

    [ObservableProperty] public partial bool IsLiked { get; set; }


    public IDesktopGame Game { get; set; }

    public bool IsShadowGame => _game?.EntityId == "4661334467366178884";

    public object Clone()
        => MemberwiseClone();

    public override string ToString()
        => Name;

    public async Task LoadDetailsAsync()
    {
        if (Game.GameType == EnumGameType.NetGame)
        {
            var text =
                (await Sessions.DesktopUser!.GetNetGameDetailsAsync(Game.EntityId)).BriefImageUrls?.FirstOrDefault();
            if (text != null) BackgroundImageUrl = text;
        }
    }

    public async Task RefreshCharactersAsync()
    {
        if (!Sessions.HadDesktopLogin()) return;
        var currentSelected = "";
        App.Logger.Debug("Refreshing role list for game '{Name}'.", Name);
        try
        {
            if (Characters.Count > 0)
            {
                var selectedCharacter = SelectedCharacter;
                if (selectedCharacter != null) currentSelected = selectedCharacter.CharacterName;
            }

            IDesktopGameCharacter[] source = Game.GameType != EnumGameType.ServerGame
                ? await Sessions.DesktopUser.GetGameCharactersAsync(Game.GameType, Game.EntityId)
                : await Sessions.DesktopUser.GetRentalGameCharactersAsync(Game.EntityId);
            var newItems = source.Select(c => new DesktopGameCharacterModel(this, c)).ToList();
            ObservableHelper.UpdateObservableCollection(Characters, newItems);
            if (Characters.Count > 0)
            {
                var desktopGameCharacterModel = Characters.FirstOrDefault(c => c.CharacterName == currentSelected);
                if (SettingsManager.Instance.CharacterSelectMode != EnumCharacterSelectMode.SelectNewest &&
                    desktopGameCharacterModel != null)
                    desktopGameCharacterModel.IsSelected = true;
                else
                    Characters.First().IsSelected = true;
            }

            OnPropertyChanged("Characters");
            App.Logger.Debug("Loaded a total of {Count} characters.", Characters.Count);
        }
        catch (Exception ex)
        {
            App.Logger.Error(ex, "Failed to load characters.");
            GrowlHelper.Error(LocalizationSource.Instance["Desktop_Error_LoadCharactersFailed"], ex.Message);
        }
    }

    public async Task<string?> AddRandomCharacter()
    {
        var i = 0;
        while (true)
        {
            if (i >= 5)
            {
                App.Logger.Error("Failed to add role. Number of attempts exceeded {TryTimes}.", 5);
                GrowlHelper.Error(LocalizationSource.Instance["Desktop_Error_AddCharacterFailed"],
                    string.Format(LocalizationSource.Instance["Desktop_Error_AddCharacterRetryFailed"], 5));
                return null;
            }

            var characterName = SettingsManager.Instance.GetRandomName();
            var (flag, flag2) = await AddCharacter(characterName, false);
            if (!flag)
            {
                if (flag2)
                {
                    i++;
                    continue;
                }

                break;
            }

            return characterName;
        }

        return null;
    }

    public async Task<(bool isSuccess, bool needRetry)> AddCharacter(string name, bool growl = true)
    {
        if (Sessions.HadDesktopLogin())
        {
            App.Logger.Debug("Attempting to add game role '{Name}'.", name);
            try
            {
                if (Game.GameType == EnumGameType.ServerGame)
                    await Sessions.DesktopUser.AddRentalGameCharacterAsync(Game.EntityId, name);
                else
                    await Sessions.DesktopUser.AddGameCharacterAsync(Game.GameType, name, Game.EntityId);
                App.Logger.Debug("Successfully added game role '{Name}'.", name);
                GrowlHelper.Success(string.Format(LocalizationSource.Instance["Desktop_Message_CharacterAdded"], name));
                await RefreshCharactersAsync();
                return (isSuccess: true, needRetry: false);
            }
            catch (Exception ex)
            {
                App.Logger.Warning(ex, "Failed to add the game role.");
                if (ex is NeteaseException { NeedRetry: not false })
                {
                    if (growl)
                        GrowlHelper.Warning(LocalizationSource.Instance["Desktop_Error_AddCharacterFailed"],
                            ex.Message);
                    return (isSuccess: false, needRetry: true);
                }

                GrowlHelper.Error(LocalizationSource.Instance["Desktop_Error_AddCharacterFailed"], ex.Message);
            }

            return (isSuccess: false, needRetry: false);
        }

        return (isSuccess: false, needRetry: false);
    }

    public async Task FastStart()
    {
        if (!Sessions.HadDesktopLogin()) return;
        GrowlHelper.Info(string.Format(LocalizationSource.Instance["Desktop_Message_FastStarting"], Name));
        var name = await AddRandomCharacter();
        if (name != null)
        {
            Characters.First(n => n.CharacterName == name).IsSelected = true;
            await StartProxy(ValueHelper.GetDesktopProxyValue(Game));
        }
    }

    public async Task StartProxy(SectionValue? sectionValue)
    {
        if (!Sessions.HadDesktopLogin()) return;
        var selectedCharacter = SelectedCharacter;
        if (selectedCharacter == null)
        {
            GrowlHelper.Warning(LocalizationSource.Instance["Common_Warning_SelectCharacter"]);
            return;
        }

        var gameId = Game.EntityId;
        var name = selectedCharacter.CharacterName;
        if (!GameInstanceManager.IsStarted(gameId, name))
        {
            App.Logger.Debug("Attempting to start proxy '{Name}'.", name);
            GameProxy gameProxy;
            try
            {
                if (Game is not EntityNetGameItem context)
                {
                    if (Game is not EntityRentalGameItem entityRentalGameItem)
                    {
                        GrowlHelper.Error(LocalizationSource.Instance["Desktop_Error_ProxyNotSupported"]);
                        return;
                    }

                    string? password = null;
                    if (entityRentalGameItem.HasPassword)
                    {
                        var (flag, text) = await DialogHelper.ShowInputDialogAsync(
                            LocalizationSource.Instance["Desktop_Dialog_PasswordTitle"],
                            LocalizationSource.Instance["Desktop_Dialog_PasswordMessage"]);
                        if (!flag) return;
                        password = text;
                    }

                    gameProxy = await Sessions.DesktopUser.StartRentalGameProxyAsync(gameId, name,
                        password, sectionValue);
                }
                else
                {
                    gameProxy =
                        await new SessionContext<DesktopSession, EntityNetGameItem>(Sessions.DesktopUser, context)
                            .StartNetGameProxyAsync(selectedCharacter.CharacterName, sectionValue);
                }
            }
            catch (Exception ex)
            {
                App.Logger.Error(ex, "Failed to start the proxy.");
                GrowlHelper.Error(LocalizationSource.Instance["Desktop_Error_StartProxyFailed"], ex.Message);
                return;
            }

            gameProxy.Title = Name;
            gameProxy.ImageUrl = ImageUrl;
            if (SettingsManager.Instance.UseGlobalProxy)
            {
                var account = SettingsManager.Instance.GlobalProxyUseAuth
                    ? new EntitySocks5Account(SettingsManager.Instance.GlobalProxyUsername,
                        SettingsManager.Instance.GlobalProxyPassword)
                    : null;
                gameProxy.Socks5 = new EntitySocks5(SettingsManager.Instance.GlobalProxyAddress,
                    SettingsManager.Instance.GlobalProxyPort, account);
            }

            gameProxy.BlockIrcMessages = SettingsManager.Instance.BlockIrcMessages;
            GrowlHelper.Success(LocalizationSource.Instance["Desktop_Message_ProxyStarted"],
                $"127.0.0.1:{gameProxy.ProxyPort}");
            var autoNavigateToInstanceAfterLaunch = SettingsManager.Instance.AutoNavigateToInstanceAfterLaunch;
            if (autoNavigateToInstanceAfterLaunch == EnumAutoNavigateToInstanceAfterLaunchType.Proxy ||
                autoNavigateToInstanceAfterLaunch == EnumAutoNavigateToInstanceAfterLaunchType.Both)
                WeakReferenceMessenger.Default.Send(new NavigationMessage(typeof(Instance)));
            else
                await RefreshCharactersAsync();
        }
        else
        {
            GrowlHelper.Warning(LocalizationSource.Instance["Common_Warning_CharacterAlreadyStarted"]);
        }
    }

    public async Task LaunchGame(SectionValue gameValue, SectionValue? proxyValue)
    {
        if (!Sessions.HadDesktopLogin()) return;
        if (SelectedCharacter != null)
        {
            var gameId = Game.EntityId;
            var name = SelectedCharacter.CharacterName;
            if (GameInstanceManager.IsStarted(gameId, name))
            {
                GrowlHelper.Warning(LocalizationSource.Instance["Common_Warning_CharacterAlreadyStarted"]);
                return;
            }

            App.Logger.Debug("Attempting to start game '{Name}'.", name);
            JavaGame javaGame;
            try
            {
                if (Game is EntityNetGameItem context)
                {
                    javaGame =
                        await new SessionContext<DesktopSession, EntityNetGameItem>(Sessions.DesktopUser, context)
                            .StartNetJavaGameAsync(name, gameValue, proxyValue,
                                SettingsManager.Instance.BlockIrcMessages);
                }
                else if (Game is EntityRentalGameItem entityRentalGameItem)
                {
                    string? password = null;
                    if (entityRentalGameItem.HasPassword)
                    {
                        var (flag, text) = await DialogHelper.ShowInputDialogAsync(
                            LocalizationSource.Instance["Desktop_Dialog_PasswordTitle"],
                            LocalizationSource.Instance["Desktop_Dialog_PasswordMessage"]);
                        if (!flag) return;
                        password = text;
                    }

                    javaGame = await Sessions.DesktopUser.StartRentalJavaGameAsync(gameId, name,
                        password, gameValue, proxyValue);
                }
                else
                {
                    if (Game is not EntityLanGameRoom room)
                    {
                        GrowlHelper.Error(LocalizationSource.Instance["Common_Error_GameNotSupported"]);
                        return;
                    }

                    javaGame = Sessions.DesktopUser.StartLanJavaGame(room, name, gameValue);
                }
            }
            catch (Exception ex)
            {
                App.Logger.Error(ex, "Failed to start the game.");
                GrowlHelper.Error(LocalizationSource.Instance["Desktop_Error_StartGameFailed"], ex.Message);
                return;
            }

            javaGame.Title = Name;
            javaGame.ImageUrl = ImageUrl;
            App.Logger.Information("Game started launch.");
            GrowlHelper.Success(LocalizationSource.Instance["Desktop_Message_GameStarted"], "");
            var autoNavigateToInstanceAfterLaunch = SettingsManager.Instance.AutoNavigateToInstanceAfterLaunch;
            if ((uint)(autoNavigateToInstanceAfterLaunch - 2) > 1u)
                await RefreshCharactersAsync();
            else
                WeakReferenceMessenger.Default.Send(new NavigationMessage(typeof(Instance)));
        }
        else
        {
            GrowlHelper.Warning(LocalizationSource.Instance["Common_Warning_SelectCharacter"]);
        }
    }

    public async Task LaunchShadowClient(SectionValue? sectionValue,
        ShadowJavaGameType type = ShadowJavaGameType.ShadowClient)
    {
        if (!Sessions.HadDesktopLogin()) return;
        if (!_shadowClientLaunchPending && !GameInstanceManager.GetAll().Any(g =>
                g is ShadowJavaGame { ClientType: not ShadowJavaGameType.None } shadowJavaGame3 && !g.Complete &&
                !g.Failed && !shadowJavaGame3.HasExited))
        {
            var entityId = Game.EntityId;
            string text;
            if ((type != ShadowJavaGameType.ShadowClientV2 && (uint)(type - 4) > 1u) || 1 == 0)
            {
                do
                {
                    text = NameGenerator.Generate();
                } while (GameInstanceManager.IsStarted(entityId, text));
            }
            else
            {
                if (SelectedCharacter == null)
                {
                    GrowlHelper.Warning(LocalizationSource.Instance["Common_Warning_SelectCharacter"]);
                    return;
                }

                text = SelectedCharacter.CharacterName;
                if (GameInstanceManager.IsStarted(entityId, text))
                {
                    GrowlHelper.Warning(LocalizationSource.Instance["Common_Warning_CharacterAlreadyStarted"]);
                    return;
                }
            }

            string key;
            try
            {
                _shadowClientLaunchPending = true;
                var shadowJavaGame = await Sessions.DesktopUser.StartShadowJavaGame(type, text,
                    SettingsManager.Instance.HeypixelHwidSpoof, sectionValue);
                key = type switch
                {
                    ShadowJavaGameType.ShadowClientV2 => "Desktop_Label_ShadowClientV2Title",
                    ShadowJavaGameType.ShadowClient => "Desktop_Label_ShadowClientV1Title",
                    ShadowJavaGameType.EnderClient => "Desktop_Label_HeadlessShadowClientTitle",
                    ShadowJavaGameType.EchoClient => "Desktop_Label_EchoClientV1Title",
                    ShadowJavaGameType.EchoClientV2 => "Desktop_Label_EchoClientV2Title",
                    _ => throw new SwitchExpressionException(type)
                };
                shadowJavaGame.Title = string.Format(LocalizationSource.Instance[key], Name);
                shadowJavaGame.ImageUrl = ImageUrl;
            }
            catch (Exception ex)
            {
                App.Logger.Error(ex, "Failed to launch shadow client.");
                GrowlHelper.Error(LocalizationSource.Instance["Desktop_Error_StartShadowClientFailed"], ex.Message);
                return;
            }
            finally
            {
                _shadowClientLaunchPending = false;
            }

            App.Logger.Information("Shadow client started.");
            key = type switch
            {
                ShadowJavaGameType.EchoClientV2 or ShadowJavaGameType.EchoClient =>
                    "Desktop_Message_LaunchingEchoClientTitle",
                ShadowJavaGameType.ShadowClient => "Desktop_Message_LaunchingShadowClientTitle",
                ShadowJavaGameType.ShadowClientV2 => "Desktop_Message_LaunchingShadowClientTitle",
                ShadowJavaGameType.EnderClient => "Desktop_Message_LaunchingEnderClientTitle",
                _ => throw new SwitchExpressionException(type)
            };
            GrowlHelper.Info(LocalizationSource.Instance[key],
                LocalizationSource.Instance["Desktop_Message_LaunchingShadowClientContent"]);
            var autoNavigateToInstanceAfterLaunch = SettingsManager.Instance.AutoNavigateToInstanceAfterLaunch;
            if ((uint)(autoNavigateToInstanceAfterLaunch - 2) > 1u)
                await RefreshCharactersAsync();
            else
                WeakReferenceMessenger.Default.Send(new NavigationMessage(typeof(Instance)));
        }
        else
        {
            GrowlHelper.Warning(LocalizationSource.Instance["Desktop_Warning_ShadowClientSingleInstance"]);
        }
    }

    public async Task OpenGameResourceFolder() => await DialogHelper.ShowGameResourceDialogAsync(Game);

    private static string GetImageUrl(IDesktopGame game)
    {
        if (game.GameType != EnumGameType.LanGame) return game.ImageUrl;
        return ImageHelper.GetImageUrl(game.GameVersion);
    }

    partial void OnIsLikedChanged(bool value)
    {
        if (!_suppressIsLikedChanged && !IsSkeleton)
        {
            if (value)
                SettingsManager.Instance.DesktopLikes.Add(Game.EntityId);
            else
                SettingsManager.Instance.DesktopLikes.Remove(Game.EntityId);
        }
    }
}
