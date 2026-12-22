using System.Text.Json.Serialization;
using Mass.Domain.Desktop.ValueObjects;

namespace Mass.Domain.Desktop.Entities;

public class EntityGetCppGameClientInfoDto
{
    [JsonPropertyName("os")]
    public string Os { get; set; } = "10.0";

    [JsonPropertyName("version")]
    public EnumGameVersion Version { get; set; } = EnumGameVersion.V_X64_CPP;

    [JsonPropertyName("entity_id")]
    public string EntityId { get; set; } = string.Empty;
}
