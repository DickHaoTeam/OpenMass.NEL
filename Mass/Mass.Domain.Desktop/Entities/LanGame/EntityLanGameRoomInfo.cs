using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Mass.Domain.Desktop.Entities.LanGame;

public class EntityLanGameRoomInfo
{
    [JsonPropertyName("hid")]
    public uint HostId { get; set; }

    [JsonPropertyName("rid")]
    public uint RoomId { get; set; }

    [JsonPropertyName("cap")]
    public uint Cap { get; set; }

    [JsonPropertyName("free")]
    public uint Free { get; set; }

    [JsonPropertyName("type")]
    public uint Type { get; set; }

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("tips")]
    public string Tips { get; set; } = string.Empty;

    [JsonPropertyName("tag_ids")]
    public List<uint> TagIds { get; set; } = [];

    [JsonPropertyName("srv")]
    public string ServerAddress { get; set; } = string.Empty;
}
