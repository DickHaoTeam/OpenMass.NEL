using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Mass.Domain.Desktop.Entities.NetGame;

public class EntityNetGameDetails
{
    [JsonPropertyName("brief_image_urls")]
    public required List<string> BriefImageUrls { get; set; }

    [JsonPropertyName("brief_summary")]
    public required string BriefSummary { get; set; }

    [JsonPropertyName("detail_description")]
    public required string DetailDescription { get; set; }

    [JsonPropertyName("developer_name")]
    public required string DeveloperName { get; set; }

    [JsonPropertyName("developer_urs")]
    public required string DeveloperUrs { get; set; }

    [JsonPropertyName("forum")]
    public required string Forum { get; set; }
}
