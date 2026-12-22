using System.Text.Json.Serialization;

namespace Mass.Game.Launcher.Cpp;

public class PlayerInfo
{
    [JsonPropertyName("user_id")]
    public required uint UserId { get; set; }

    [JsonPropertyName("user_name")]
    public required string UserName { get; set; }

    [JsonPropertyName("urs")]
    public required string Urs { get; set; }
}
