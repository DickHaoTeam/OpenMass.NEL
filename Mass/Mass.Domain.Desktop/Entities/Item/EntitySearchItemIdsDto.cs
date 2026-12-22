using System.Text.Json.Serialization;

namespace Mass.Domain.Desktop.Entities.Item;

public class EntitySearchItemIdsDto
{
    [JsonPropertyName("channel_id")]
    public required string ChannelId { get; set; }

    [JsonPropertyName("entity_ids")]
    public required string[] EntityIds { get; set; }

    [JsonPropertyName("is_has")]
    public bool IsHas { get; set; } = true;

    [JsonPropertyName("with_price")]
    public int WithPrice { get; set; } = 1;

    [JsonPropertyName("with_title_image")]
    public int WithTitleImage { get; set; } = 1;
}
