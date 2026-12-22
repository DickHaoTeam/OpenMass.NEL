using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Mass.Game.Launcher.Entities.Transfer;

public class EntityJoinRoomResponse
{
    [JsonPropertyName("code")]
    public byte Code { get; set; }

    [JsonPropertyName("players")]
    public List<uint> Players { get; set; } = [];

    [JsonPropertyName("enable_rtc")]
    public bool EnableRtc { get; set; }
}
