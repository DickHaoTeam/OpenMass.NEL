using System.Text.Json.Serialization;

namespace Mass.Game.Launcher.Entities.Java;

public class EntityModSettings
{
    [JsonPropertyName("GamePopUP")]
    public bool GamePopup { get; set; }

    [JsonPropertyName("LazyDFU")]
    public bool LazyDfu { get; set; } = true;

    [JsonPropertyName("NetworkEncrypt")]
    public bool NetworkEncrypt { get; set; } = true;

    [JsonPropertyName("NetworkCompressionThreshold")]
    public int NetworkCompressionThreshold { get; set; } = 128;

    [JsonPropertyName("Result")]
    public EntityGameException Result { get; set; } = new();
}
