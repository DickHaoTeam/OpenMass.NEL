using System.Text.Json.Serialization;

namespace Mass.Domain.Entities.Dns;

public class EntityDnsAnswer
{
    [JsonPropertyName("data")] public string Ip { get; set; } = string.Empty;
}
