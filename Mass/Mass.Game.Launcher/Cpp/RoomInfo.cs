using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Mass.Game.Launcher.Cpp;

public class RoomInfo
{
    [JsonPropertyName("ip")]
    public required string Ip { get; set; }

    [JsonPropertyName("port")]
    public required int Port { get; set; }

    [JsonPropertyName("room_name")]
    public required string RoomName { get; set; }

    [JsonPropertyName("enter_password")]
    public string EnterPassword { get; set; } = "";

    [JsonPropertyName("token")]
    public required string Token { get; set; }

    [JsonPropertyName("room_id")]
    public int RoomId { get; set; }

    [JsonPropertyName("host_id")]
    public long HostId { get; set; }

    [JsonPropertyName("allow_pe")]
    public bool AllowPe { get; set; } = true;

    [JsonPropertyName("max_player")]
    public int MaxPlayer { get; set; }

    [JsonPropertyName("visibility_mode")]
    public int VisibilityMode { get; set; }

    [JsonPropertyName("item_ids")]
    public required List<string> ItemIds { get; set; }

    [JsonPropertyName("tag_ids")]
    public List<uint>? TagIds { get; set; }

    [JsonPropertyName("simple_game_version")]
    public int SimpleGameVersion { get; set; }

    [JsonPropertyName("create_room_extra_bits")]
    public string? CreateRoomExtraBits { get; set; }

    [JsonPropertyName("signal_web_port")]
    public int SignalWebPort { get; set; }

    [JsonPropertyName("in_webrtc_gray")]
    public bool InWebrtcGray { get; set; }

    [JsonPropertyName("mod_pre_download")]
    public bool ModPreDownload { get; set; }
}
