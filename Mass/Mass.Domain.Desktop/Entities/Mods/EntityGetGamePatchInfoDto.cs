using System.Text.Json.Serialization;
using Mass.Domain.Desktop.ValueObjects;

namespace Mass.Domain.Desktop.Entities.Mods;

public class EntityGetGamePatchInfoDto
{
    [JsonPropertyName("mc_version")]
    public required EnumGameVersion McVersion { get; set; }
}
