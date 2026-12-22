using System;
using System.Text.Json.Serialization;
using Mass.Domain.Desktop.ValueObjects;

namespace Mass.Domain.Desktop.Entities.Mods;

public class EntityItemDownload
{
    [JsonPropertyName("item_id")]
    public string ItemId { get; set; } = string.Empty;

    [JsonPropertyName("user_id")]
    public string UserId { get; set; } = string.Empty;

    [JsonPropertyName("itype")]
    public EnumItemType ItemType { get; set; }

    [JsonPropertyName("mtypeid")]
    public EnumItemMasterType MasterType { get; set; }

    [JsonPropertyName("stypeid")]
    public EnumItemSubType SubType { get; set; }

    [JsonPropertyName("sub_entities")]
    public EntitySubItemDownload[] SubEntities { get; set; } = [];

    [JsonPropertyName("sub_mod_list")]
    public ulong[] SubModList { get; set; } = [];

    public string ResourceName => $"{ItemId}@{(int)MasterType}@0";
}
