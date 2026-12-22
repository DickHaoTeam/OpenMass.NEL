using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Mass.Domain.Mobile.Entities.NetGame;

public class EntityNetGameDetails
{
    [JsonPropertyName("pic_url_list")]
    public required List<string> PictureUrls { get; set; }

    [JsonPropertyName("developer_name")]
    public required string DeveloperName { get; set; }
}
