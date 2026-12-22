using System.Text.Json.Serialization;
using Mass.Domain.Desktop.ValueObjects;

namespace Mass.Domain.Desktop.Entities.Skin;

public class EntityGetOwnedSkinsDto
{
    [JsonPropertyName("mtype_id")]
    public EnumItemMasterType MasterTypeId { get; set; } = EnumItemMasterType.Apperance;

    [JsonPropertyName("itype")]
    public EnumItemType ItemType { get; set; } = EnumItemType.Component;

    [JsonPropertyName("length")]
    public required int Length { get; set; }

    [JsonPropertyName("offset")]
    public required int Offset { get; set; }
}
