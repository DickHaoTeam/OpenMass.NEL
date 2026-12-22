using System.Text.Json.Serialization;

namespace Mass.Game.Launcher.Entities.Rpc;

public class EntityOtherEnterWorld
{
    [JsonPropertyName("id")]
    public short Id { get; set; }

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("uuid")]
    public string Uuid { get; set; } = string.Empty;
}
