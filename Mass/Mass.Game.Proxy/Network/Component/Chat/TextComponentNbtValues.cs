using System.Text.Json.Serialization;
using Mass.Game.Proxy.Network.Component.Chat.Serialization;

namespace Mass.Game.Proxy.Network.Component.Chat;

public class TextComponentNbtValues : TextComponent
{
    public TextComponentNbtValues()
        : base("nbt")
    {
    }

    [JsonPropertyName("source")] public string? Source { get; set; }

    [JsonPropertyName("nbt")] public string Nbt { get; set; } = string.Empty;

    [JsonPropertyName("interpret")]
    [JsonConverter(typeof(NullableBoolAsNumberJsonConverter))]
    public bool? Interpret { get; set; }

    [JsonPropertyName("separator")] public TextComponent? Separator { get; set; }

    [JsonPropertyName("block")] public string Block { get; set; } = string.Empty;

    [JsonPropertyName("entity")] public string Entity { get; set; } = string.Empty;

    [JsonPropertyName("storage")] public string Storage { get; set; } = string.Empty;
}
