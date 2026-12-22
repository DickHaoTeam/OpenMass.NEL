using System.Text.Json.Serialization;
using Mass.Domain.Desktop.Interfaces;

namespace Mass.Domain.Desktop.Entities.Skin;

public class EntityOwnedSkinItem : IDesktopSkin
{
    [JsonPropertyName("iid")]
    public string ItemId { get; set; } = string.Empty;

    [JsonPropertyName("entity_id")]
    public string EntityId
    {
        get
        {
            return ItemId;
        }
        set
        {
        }
    }

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("brief")]
    public string Brief { get; set; } = string.Empty;

    [JsonPropertyName("brief_summary")]
    public string BriefSummary
    {
        get
        {
            return Brief;
        }
        set
        {
        }
    }

    [JsonPropertyName("image_url")]
    public string ImageUrl { get; set; } = string.Empty;
}
