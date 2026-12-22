using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using Mass.Application.Helpers;
using Mass.Application.Netease;
using Mass.Common.Helpers;
using Mass.Game.Proxy.Minecraft.Protocol;
using Mass.WinUI.Enums;
using Mass.WinUI.Helpers;
using Mass.WinUI.Models;
using Matrix.Core.Java;
using Microsoft.UI.Xaml;

namespace Mass.WinUI.Managers;

public class SettingsManager
{
    public static SettingsManager Instance { get; private set; } = new();

    [JsonPropertyName("mass_username")] public string MassUsername { get; set; } = string.Empty;

    [JsonPropertyName("mass_password")] public string EncryptMassPassword { get; set; } = string.Empty;

    [JsonIgnore]
    public string MassPassword
    {
        get => PasswordHelper.Decrypt(Convert.FromBase64String(EncryptMassPassword));
        set => EncryptMassPassword = Convert.ToBase64String(PasswordHelper.Encrypt(value));
    }

    [JsonPropertyName("auto_login")] public bool AutoLogin { get; set; }

    [JsonPropertyName("language")] public string Language { get; set; } = CultureInfo.CurrentUICulture.Name;

    [JsonPropertyName("theme")] public ElementTheme Theme { get; set; }

    [JsonPropertyName("backdrop")] public EnumBackdropType Backdrop { get; set; }

    [JsonPropertyName("notification_sound")]
    public bool NotificationSound { get; set; } = true;

    [JsonPropertyName("login_type")] public EnumLoginMethodType LoginType { get; set; } = EnumLoginMethodType.Popup;

    [JsonPropertyName("cache_login")] public bool CacheLogin { get; set; } = true;

    [JsonPropertyName("frame_animation")]
    public EnumFrameAnimation FrameAnimation { get; set; } = EnumFrameAnimation.DrillIn;

    [JsonPropertyName("set_random_nickname")]
    public bool SetRandomNickname { get; set; } = true;

    [JsonPropertyName("random_name_type")]
    public EnumRandomNameType RandomNameType { get; set; } = EnumRandomNameType.NetEaseChinese;

    [JsonPropertyName("character_select_mode")]
    public EnumCharacterSelectMode CharacterSelectMode { get; set; }

    [JsonPropertyName("close_login_window")]
    public EnumCloseLoginWindowMode CloseLoginWindow { get; set; } = EnumCloseLoginWindowMode.HistoryLoginOnly;

    [JsonPropertyName("select_page")] public EnumSelectPage SelectPage { get; set; } = EnumSelectPage.Desktop;

    [JsonPropertyName("auto_nav_instance_on_launch")]
    public EnumAutoNavigateToInstanceAfterLaunchType AutoNavigateToInstanceAfterLaunch { get; set; } =
        EnumAutoNavigateToInstanceAfterLaunchType.Game;

    [JsonPropertyName("shadow_java_game_type")]
    public ShadowJavaGameType ShadowJavaGameType { get; set; } = ShadowJavaGameType.ShadowClient;

    [JsonPropertyName("block_irc_messages")]
    public bool BlockIrcMessages { get; set; }

    [JsonPropertyName("use_global_proxy")] public bool UseGlobalProxy { get; set; }

    [JsonPropertyName("global_proxy_address")]
    public string GlobalProxyAddress { get; set; } = string.Empty;

    [JsonPropertyName("global_proxy_port")]
    public int GlobalProxyPort { get; set; } = 1080;

    [JsonPropertyName("global_proxy_use_auth")]
    public bool GlobalProxyUseAuth { get; set; }

    [JsonPropertyName("global_proxy_username")]
    public string GlobalProxyUsername { get; set; } = string.Empty;

    [JsonPropertyName("global_proxy_password")]
    public string GlobalProxyPassword { get; set; } = string.Empty;

    [JsonPropertyName("desktop_likes")]
    public ReverseOrderedSet<string> DesktopLikes { get; set; } = new(ProtocolManager.GetAvailableGameIds());

    [JsonPropertyName("users")] public ReverseOrderedSet<NeteaseAccount> Users { get; set; } = [];

    [JsonPropertyName("sections")] public Dictionary<string, Dictionary<string, object>> Sections { get; set; } = [];

    [JsonIgnore]
    public bool HeypixelHwidSpoof
    {
        get
        {
            var flag = !Sections.TryGetValue("4661334467366178884-protocol", out var value) || value == null;
            if (!flag)
            {
                var valueOrDefault = value!.GetValueOrDefault("hwid-spoof", true);
                var flag2 = valueOrDefault is bool flag3
                    ? flag3
                    : valueOrDefault is not JsonElement jsonElement || jsonElement.GetBoolean();
                flag = flag2;
            }

            return flag;
        }
    }

    public static SettingsManager Load()
    {
        Instance = ConfigHelper.Get("data/settings.json", new SettingsManager()) ?? new SettingsManager();
        var shadowJavaGameType = Instance.ShadowJavaGameType;
        if ((uint)(shadowJavaGameType - 4) <= 1u)
        {
            Instance.ShadowJavaGameType = ShadowJavaGameType.EnderClient;
            Save();
        }

        return Instance;
    }

    public static void Save()
    {
        try
        {
            ConfigHelper.Set("data/settings.json", Instance);
            ConfigHelper.Logger.Information("Settings configuration file has been automatically saved.");
        }
        catch (Exception exception)
        {
            ConfigHelper.Logger.Warning(exception, "Failed to save the settings configuration file.");
        }
    }

    public string GetRandomName()
    {
        return RandomNameType switch
        {
            EnumRandomNameType.MinecraftEnglish => NameGenerator.Generate(),
            EnumRandomNameType.NetEaseChinese => Netease.GetRandomName(),
            _ => RandomHelper.GetString(10)
        };
    }
}
