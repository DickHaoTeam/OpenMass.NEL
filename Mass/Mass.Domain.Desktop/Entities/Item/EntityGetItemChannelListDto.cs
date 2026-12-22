using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Mass.Domain.Desktop.Entities.Item;

public class EntityGetItemChannelListDto
{
    [JsonPropertyName("item_id_list")]
    public required List<string> ItemIdList { get; set; }

    [JsonPropertyName("channel_id")]
    public required int ChannelId { get; set; }
}
