using System.Text.Json.Serialization;

namespace Mass.Domain.Entities.Netease.Opt;

public class EntityOptInfo
{
    [JsonPropertyName("deviceid")] public string DeviceId { get; set; } = "6A4B-A3A3-D87C-11C5-6477";

    [JsonPropertyName("gameid")] public required string GameId { get; set; }

    [JsonPropertyName("network")] public string Network { get; set; } = "wifi";

    [JsonPropertyName("sys")] public string Sys { get; set; } = "cpp";

    [JsonPropertyName("version")] public string Version { get; set; } = "1.0.9";
}
