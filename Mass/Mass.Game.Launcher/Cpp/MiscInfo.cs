using System.Text.Json.Serialization;

namespace Mass.Game.Launcher.Cpp;

public class MiscInfo
{
    [JsonPropertyName("multiplayer_game_type")]
    public int MultiplayerGameType { get; set; } = 100;

    [JsonPropertyName("auth_server_url")]
    public required string AuthServerUrl { get; set; }

    [JsonPropertyName("launcher_port")]
    public required int LauncherPort { get; set; }

    [JsonPropertyName("sensitive_word_file")]
    public string SensitiveWordFile { get; set; } = "";
}
