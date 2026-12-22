using System.Text.Json.Serialization;

namespace Mass.Game.Proxy.Network.Component.Chat;

public class TextComponentKeybind : TextComponent
{
    public TextComponentKeybind()
        : base("keybind")
    {
    }

    [JsonPropertyName("keybind")] public string Keybind { get; set; } = string.Empty;
}
