using System.Text.Json.Serialization;

namespace Mass.Domain.Entities.Netease.Opt;

public class EntityOptInitBoxDto
{
    [JsonPropertyName("info")] public required EntityOptInfo Info { get; set; }
}
