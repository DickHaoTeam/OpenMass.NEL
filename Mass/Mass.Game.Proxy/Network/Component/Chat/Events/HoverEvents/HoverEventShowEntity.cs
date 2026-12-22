using System;
using System.Text.Json.Serialization;
using Mass.Game.Proxy.Network.Component.Chat.Serialization;

namespace Mass.Game.Proxy.Network.Component.Chat.Events.HoverEvents;

public class HoverEventShowEntity : HoverEvent
{
    public HoverEventShowEntity()
        : base("show_entity")
    {
    }

    [JsonPropertyName("name")] public TextComponent? Name { get; set; }

    [JsonPropertyName("type")] public string? Type { get; set; }

    [JsonPropertyName("id")]
    [JsonConverter(typeof(UuidConverter))]
    public Guid? Id { get; set; }

    [JsonPropertyName("value")] public TextComponent? Value { get; set; }
}
