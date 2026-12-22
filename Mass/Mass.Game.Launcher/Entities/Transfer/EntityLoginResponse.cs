using System.Text.Json.Serialization;

namespace Mass.Game.Launcher.Entities.Transfer;

public class EntityLoginResponse
{
    [JsonPropertyName("code")]
    public byte Code { get; set; }
}
