using System.Text.Json.Serialization;

namespace Mass.Domain.Desktop.Entities.LanGame;

public class EntityGetSingleLanGameRoomDto
{
    [JsonPropertyName("hid")]
    public required uint HostId { get; set; }

    [JsonPropertyName("rid")]
    public required uint RoomId { get; set; }
}
