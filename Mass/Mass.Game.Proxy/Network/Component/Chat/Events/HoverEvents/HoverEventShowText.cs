using System.Text.Json.Serialization;

namespace Mass.Game.Proxy.Network.Component.Chat.Events.HoverEvents;

public class HoverEventShowText : HoverEvent
{
    public HoverEventShowText()
        : base("show_text")
    {
    }

    [JsonPropertyName("contents")] public TextComponent? Contents { get; set; }

    [JsonPropertyName("value")] public TextComponent? Value { get; set; }
}
