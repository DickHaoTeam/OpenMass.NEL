using System.Text.Json.Serialization;
using Mass.Domain.Desktop.Converters;
using Mass.Domain.Desktop.ValueObjects;

namespace Mass.Domain.Desktop.Entities.NetGame;

public class EntityNetGameVersion
{
    [JsonConverter(typeof(GameVersionIdConverter))]
    [JsonPropertyName("mc_version_id")]
    public EnumGameVersion GameVersion { get; set; }

    [JsonPropertyName("item_id")]
    public string ItemId { get; set; } = string.Empty;

    [JsonPropertyName("java_version")]
    public EnumJavaType JavaVersion { get; set; }
}
