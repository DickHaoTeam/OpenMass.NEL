using System;
using System.Text.Json.Serialization;
using Mass.Common.Helpers;
using Mass.Game.Proxy.Network.Component.Chat.Events.ClickEvents;

namespace Mass.Game.Proxy.Network.Component.Chat.Events;

public abstract class ClickEvent
{
    private static readonly BiDictionary<string, Type> ClickEvents;

    static ClickEvent()
    {
        ClickEvents = [];
        Register("change_page", typeof(ClickEventChangePage));
        Register("copy_to_clipboard", typeof(ClickEventCopyClipboard));
        Register("open_file", typeof(ClickEventOpenFile));
        Register("open_url", typeof(ClickEventOpenUrl));
        Register("run_command", typeof(ClickEventRunCommand));
        Register("suggest_command", typeof(ClickEventSuggestCommand));
    }

    protected ClickEvent(string value)
    {
        Action = GetAction(GetType());
        Value = value;
    }

    [JsonPropertyName("action")] public string Action { get; set; }

    [JsonPropertyName("value")] public string Value { get; set; }

    private static void Register(object action, object type) => ClickEvents[(string)action] = (Type)type;

    public static string GetAction(Type type)
    {
        if (!ClickEvents.TryGetKey(type, out var key))
            throw new ArgumentOutOfRangeException("type", type, "type " + type.Name + " does not match any action");
        return key;
    }

    public static ClickEvent Create(string action, string value)
    {
        if (!ClickEvents.TryGetValue(action, out var value2))
            throw new ArgumentOutOfRangeException("action", action,
                "action " + action + " does not match any click event");
        return Activator.CreateInstance(value2, value) as ClickEvent ??
               throw new ApplicationException("create " + action + " failed");
    }
}
