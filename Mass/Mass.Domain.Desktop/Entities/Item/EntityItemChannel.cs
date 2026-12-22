using System.Text.Json.Serialization;

namespace Mass.Domain.Desktop.Entities.Item;

public class EntityItemChannel
{
    [JsonPropertyName("channel_id")]
    public string ChannelId { get; set; } = string.Empty;

    [JsonPropertyName("item_id")]
    public string ItemId { get; set; } = string.Empty;

    [JsonPropertyName("title_image_url")]
    public string TitleImageUrl { get; set; } = string.Empty;
}
