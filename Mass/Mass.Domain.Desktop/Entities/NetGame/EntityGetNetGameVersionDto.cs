using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Mass.Domain.Desktop.Entities.NetGame;

public class EntityGetNetGameVersionDto
{
    [JsonPropertyName("item_ids")]
    public required List<string> ItemIds { get; set; }
}
