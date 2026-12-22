using System.Text.Json.Serialization;

namespace Mass.Game.Proxy.Network.Component.Chat;

public class TextComponentEntityNames : TextComponent
{
    public TextComponentEntityNames()
        : base("selector")
    {
    }

    [JsonPropertyName("selector")] public string Selector { get; set; } = string.Empty;

    [JsonPropertyName("separator")] public TextComponent? Separator { get; set; }
}
