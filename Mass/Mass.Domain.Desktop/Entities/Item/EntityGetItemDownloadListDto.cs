using System;
using System.Text.Json.Serialization;

namespace Mass.Domain.Desktop.Entities.Item;

public class EntityGetItemDownloadListDto
{
    [JsonPropertyName("item_id_list")]
    public required ulong[] ItemIdList { get; set; } = [];
}
