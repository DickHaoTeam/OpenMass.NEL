using System;
using System.Text.Json.Serialization;

namespace Mass.Domain.Desktop.Entities.LanGame;

public class EntityRelatedLanGameRoomResponse
{
    [JsonPropertyName("code")]
    public int Code { get; set; }

    [JsonPropertyName("list")]
    public EntityLanGameRoomInfo[] List { get; set; } = [];
}
