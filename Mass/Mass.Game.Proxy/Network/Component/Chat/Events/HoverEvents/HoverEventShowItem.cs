using System.Text.Json.Serialization;

namespace Mass.Game.Proxy.Network.Component.Chat.Events.HoverEvents;

public class HoverEventShowItem : HoverEvent
{
    public HoverEventShowItem()
        : base("show_item")
    {
    }

    [JsonPropertyName("id")] public string? Id { get; set; }

    [JsonPropertyName("count")] public int? Count { get; set; }

    [JsonPropertyName("components")] public object? Components { get; set; }

    [JsonPropertyName("value")] public TextComponent? Value { get; set; }
}
