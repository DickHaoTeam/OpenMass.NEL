using System.Text.Json.Serialization;

namespace Mass.Domain.Desktop.Entities.Item;

public class EntityPurchaseItemDto
{
    [JsonPropertyName("item_id")]
    public required string ItemId { get; set; }

    [JsonPropertyName("user_id")]
    public required string UserId { get; set; }

    [JsonPropertyName("batch_count")]
    public int BatchCount { get; set; } = 1;

    [JsonPropertyName("buy_path")]
    public string BuyPath { get; set; } = "PC_H5_COMPONENT_DETAIL";

    [JsonPropertyName("diamond")]
    public int Diamond { get; set; }

    [JsonPropertyName("entity_id")]
    public int EntityId { get; set; }

    [JsonPropertyName("item_level")]
    public int ItemLevel { get; set; }

    [JsonPropertyName("last_play_time")]
    public long LastPlayTime { get; set; }

    [JsonPropertyName("purchase_time")]
    public long PurchaseTime { get; set; }

    [JsonPropertyName("total_play_time")]
    public long TotalPlayTime { get; set; }
}
