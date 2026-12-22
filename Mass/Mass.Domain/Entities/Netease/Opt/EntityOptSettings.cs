using System.Text.Json.Serialization;

namespace Mass.Domain.Entities.Netease.Opt;

public class EntityOptSettings
{
    [JsonPropertyName("enable")] public bool Enable { get; set; }

    [JsonPropertyName("taskTimeout")] public int TaskTimeout { get; set; }

    [JsonPropertyName("updateInterval")] public int UpdateInterval { get; set; }
}
