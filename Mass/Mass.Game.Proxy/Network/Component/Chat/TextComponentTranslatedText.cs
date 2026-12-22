using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Mass.Game.Proxy.Network.Component.Chat;

public class TextComponentTranslatedText : TextComponent
{
    public TextComponentTranslatedText()
        : base("translatable")
    {
    }

    [JsonPropertyName("translate")] public string Translate { get; set; } = string.Empty;

    [JsonPropertyName("fallback")] public string? Fallback { get; set; }

    [JsonPropertyName("with")] public List<TextComponent>? With { get; set; }
}
