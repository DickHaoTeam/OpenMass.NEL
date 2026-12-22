using System.Text.Json.Serialization;

namespace Mass.Domain.Desktop.Entities.LanGame;

public class EntitySingleLanGameRoomResponse
{
    [JsonPropertyName("code")]
    public int Code { get; set; }

    [JsonPropertyName("info")]
    public EntityLanGameRoomInfo? Info { get; set; }
}
