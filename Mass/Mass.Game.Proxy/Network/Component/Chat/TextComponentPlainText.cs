using System.Text.Json.Serialization;

namespace Mass.Game.Proxy.Network.Component.Chat;

public class TextComponentPlainText : TextComponent
{
    public TextComponentPlainText()
        : base("text")
    {
    }

    [JsonPropertyName("text")] public string Text { get; set; } = string.Empty;
}
