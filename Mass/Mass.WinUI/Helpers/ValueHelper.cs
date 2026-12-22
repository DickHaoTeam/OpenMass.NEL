using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using Mass.Common.Helpers;
using Mass.Domain.Desktop.Interfaces;
using Mass.Domain.Mobile.Interfaces;
using Mass.Domain.Value;
using Mass.Game.Launcher.Values;
using Mass.Game.Proxy.Minecraft.Protocol;
using Mass.WinUI.Localization;
using Mass.WinUI.Managers;

namespace Mass.WinUI.Helpers;

public static class ValueHelper
{
    public static ObservableCollection<ConfigValue> GetMobileValue(IMobileGame game)
        => [GetMobileGameValue(game)];

    public static ObservableCollection<ConfigValue> GetDesktopValue(IDesktopGame game)
    {
        ObservableCollection<ConfigValue> observableCollection = [];
        var desktopProxyValue = GetDesktopProxyValue(game);
        if (desktopProxyValue != null) observableCollection.Add(desktopProxyValue);
        observableCollection.Add(GetDesktopGameValue(game));
        return observableCollection;
    }

    public static SectionValue? GetDesktopProxyValue(IDesktopGame game)
    {
        var text = game.EntityId + "-protocol";
        var section = GetSection(text);
        var value = ProtocolManager.GetValue(game.EntityId);
        if (value == null) return null;
        return new SectionValue(LocalizationSource.Instance["ValueHelper_Section_Protocol"])
        {
            Id = "protocol",
            Items =
            [
                new ExpanderValue
                {
                    Icon = ValueIcon.PuzzlePiece,
                    Key = "expand",
                    DisplayName = string.Format(LocalizationSource.Instance["ValueHelper_Section_ProtocolName"],
                        game.Name),
                    Description = string.Format(LocalizationSource.Instance["ValueHelper_Section_ProtocolDescription"],
                        game.Name),
                    Items = value
                }.SetId(text).Load(section)
            ]
        };
    }

    private static SectionValue GetDesktopGameValue(IDesktopGame game)
    {
        var text = game.EntityId + "-game";
        var section = GetSection(text);
        var desktopValue = GameValue.GetDesktopValue(game.EntityId, game.GameVersion);
        return new SectionValue(LocalizationSource.Instance["ValueHelper_Section_Game"])
        {
            Id = "game",
            Items =
            [
                new ExpanderValue
                {
                    Icon = ValueIcon.Games,
                    Key = "expand",
                    DisplayName = string.Format(LocalizationSource.Instance["ValueHelper_Section_GameName"],
                        game.Name),
                    Description = string.Format(LocalizationSource.Instance["ValueHelper_Section_GameDescription"],
                        game.Name),
                    Items = desktopValue
                }.SetId(text).Load(section)
            ]
        };
    }

    private static SectionValue GetMobileGameValue(IMobileGame game)
    {
        var text = game.EntityId + "-game";
        var section = GetSection(text);
        var mobileValue = GameValue.GetMobileValue(game.EntityId);
        return new SectionValue(LocalizationSource.Instance["ValueHelper_Section_Game"])
        {
            Id = "game",
            Items =
            [
                new ExpanderValue
                {
                    Icon = ValueIcon.Games,
                    Key = "expand",
                    DisplayName = string.Format(LocalizationSource.Instance["ValueHelper_Section_GameName"],
                        game.Name),
                    Description = string.Format(LocalizationSource.Instance["ValueHelper_Section_GameDescription"],
                        game.Name),
                    Items = mobileValue
                }.SetId(text).Load(section)
            ]
        };
    }

    private static Dictionary<string, object> GetSection(string key = "base")
    {
        if (!SettingsManager.Instance.Sections.TryGetValue(key, out var value)) value = [];
        return value.ToDictionary(kvp => kvp.Key, kvp => JsonHelper.ToObject(kvp.Value)!);
    }

    public static void UpdateSectionValue(string id, string key, object value)
    {
        var sections = SettingsManager.Instance.Sections;
        if (!sections.TryGetValue(id, out var value2)) value2 = [];
        value2[key] = value;
        sections[id] = value2;
        SettingsManager.Save();
    }
}
