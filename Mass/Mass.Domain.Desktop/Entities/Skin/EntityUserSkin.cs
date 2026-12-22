using System.Text.Json.Serialization;
using Mass.Domain.Desktop.ValueObjects;

namespace Mass.Domain.Desktop.Entities.Skin;

public class EntityUserSkin
{
    [JsonPropertyName("game_type")]
    public EnumGameType GameType { get; set; }

    [JsonPropertyName("skin_id")]
    public string SkinId { get; set; } = string.Empty;

    [JsonPropertyName("skin_mode")]
    public int SkinMode { get; set; }

    [JsonPropertyName("skin_type")]
    public int SkinType { get; set; }
}
