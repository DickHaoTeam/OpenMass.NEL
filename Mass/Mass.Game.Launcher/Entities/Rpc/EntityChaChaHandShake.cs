using System.Text.Json.Serialization;

namespace Mass.Game.Launcher.Entities.Rpc;

public class EntityChaChaHandShake
{
    [JsonPropertyName("a")]
    public short A { get; set; }

    [JsonPropertyName("key")]
    public string Key { get; set; } = string.Empty;
}
