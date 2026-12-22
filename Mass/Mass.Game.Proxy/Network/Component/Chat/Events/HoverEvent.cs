using System.Text.Json.Serialization;

namespace Mass.Game.Proxy.Network.Component.Chat.Events;

public abstract class HoverEvent(string action)
{
    [JsonPropertyName("action")] public string Action { get; set; } = action;
}
