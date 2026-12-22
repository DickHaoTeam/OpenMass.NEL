using System.Text.Json.Serialization;
using Mass.Domain.Desktop.ValueObjects;

namespace Mass.Domain.Desktop.Entities.Skin;

public class EntityGetSkinsDto
{
    [JsonPropertyName("is_has")]
    public bool IsHas { get; set; } = true;

    [JsonPropertyName("item_type")]
    public EnumItemType ItemType { get; set; } = EnumItemType.Component;

    [JsonPropertyName("length")]
    public required int Length { get; set; }

    [JsonPropertyName("master_type_id")]
    public EnumItemMasterType MasterTypeId { get; set; } = EnumItemMasterType.Apperance;

    [JsonPropertyName("offset")]
    public required int Offset { get; set; }

    [JsonPropertyName("price_type")]
    public int PriceType { get; set; } = 3;

    [JsonPropertyName("secondary_type_id")]
    public string SecondaryTypeId { get; set; } = "31";
}
