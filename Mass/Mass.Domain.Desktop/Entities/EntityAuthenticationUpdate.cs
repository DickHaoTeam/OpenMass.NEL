using System.Text.Json.Serialization;

namespace Mass.Domain.Desktop.Entities;

public class EntityAuthenticationUpdate
{
    [JsonPropertyName("entity_id")]
    public ulong EntityId { get; set; }
}
