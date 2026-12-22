using System.Text.Json.Serialization;
using Mass.Domain.Desktop.ValueObjects;

namespace Mass.Domain.Desktop.Entities.Skin;

public class EntitySkinSetting
{
    [JsonConverter(typeof(JsonStringEnumConverter))]
    [JsonPropertyName("client_type")]
    public EnumGameClientType ClientType { get; set; } = EnumGameClientType.java;

    [JsonPropertyName("game_type")]
    public required EnumGameType GameType { get; set; }

    [JsonPropertyName("skin_id")]
    public required long SkinId { get; set; }

    [JsonPropertyName("skin_mode")]
    public int SkinMode { get; set; } = 1;

    [JsonPropertyName("skin_type")]
    public int SkinType { get; set; } = 31;
}
