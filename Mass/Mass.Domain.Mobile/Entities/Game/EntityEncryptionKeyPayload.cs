using System.Text.Json.Serialization;

namespace Mass.Domain.Mobile.Entities.Game;

public class EntityEncryptionKeyPayload
{
    [JsonPropertyName("itemId")]
    public required string ItemId { get; set; }

    [JsonPropertyName("contentUuid")]
    public required string ContentUuid { get; set; }

    [JsonPropertyName("contentKey")]
    public required byte[] ContentKey { get; set; }

    [JsonPropertyName("version")]
    public required int Version { get; set; }

    [JsonPropertyName("expiredAt")]
    public required long ExpiredAt { get; set; }
}
