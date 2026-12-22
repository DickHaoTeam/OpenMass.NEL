using System.Text.Json.Serialization;

namespace Mass.Domain.Mobile.Entities.Game;

public class EntityGetEncryptionKeyDto
{
    [JsonPropertyName("device_id")]
    public required string DeviceId { get; set; }

    [JsonPropertyName("item_id")]
    public required string ItemId { get; set; }
}
