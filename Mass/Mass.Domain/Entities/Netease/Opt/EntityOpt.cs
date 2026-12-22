using System.Text.Json.Serialization;

namespace Mass.Domain.Entities.Netease.Opt;

public class EntityOpt
{
    [JsonPropertyName("regex")] public required EntityOptRegex Regex { get; set; }

    [JsonPropertyName("settings")] public required EntityOptSettings Settings { get; set; }
}
