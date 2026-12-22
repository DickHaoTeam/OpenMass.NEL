using System.Text.Json.Serialization;

namespace Mass.Domain.Desktop.Entities.MPay;

public class EntityMPayDevice
{
    [JsonPropertyName("id")]
    public required string Id { get; set; }

    [JsonPropertyName("key")]
    public required string Key { get; set; }
}
