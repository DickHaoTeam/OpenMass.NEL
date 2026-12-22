using System.Text.Json.Serialization;

namespace Mass.Domain.Desktop.Entities.Item;

public class EntityItemPurchase
{
    [JsonPropertyName("buy_type")]
    public int BuyType { get; set; }

    [JsonPropertyName("entity_id")]
    public string EntityId { get; set; } = string.Empty;
}
