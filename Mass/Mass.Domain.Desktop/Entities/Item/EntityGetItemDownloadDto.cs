using System.Text.Json.Serialization;

namespace Mass.Domain.Desktop.Entities.Item;

public class EntityGetItemDownloadDto
{
    [JsonPropertyName("item_id")]
    public required ulong ItemId { get; set; }

    [JsonPropertyName("length")]
    public int Length { get; set; }

    [JsonPropertyName("offset")]
    public int Offset { get; set; }
}
