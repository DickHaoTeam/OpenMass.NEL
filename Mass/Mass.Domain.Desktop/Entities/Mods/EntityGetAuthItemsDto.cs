using System.Text.Json.Serialization;
using Mass.Domain.Desktop.ValueObjects;

namespace Mass.Domain.Desktop.Entities.Mods;

public class EntityGetAuthItemsDto
{
    [JsonPropertyName("game_type")]
    public required EnumGameType GameType { get; set; }

    [JsonPropertyName("mc_version_id")]
    public required EnumGameVersion GameVersion { get; set; }
}
