using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Mass.Domain.Desktop.Entities.Skin;

public class EntitySkinSettings
{
    [JsonPropertyName("skin_settings")]
    public required List<EntitySkinSetting> SkinSettings { get; set; }
}
