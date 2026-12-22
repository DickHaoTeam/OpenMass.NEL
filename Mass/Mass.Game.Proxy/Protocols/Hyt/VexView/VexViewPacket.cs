using System.Text.Json.Serialization;

namespace Mass.Game.Proxy.Protocols.Hyt.VexView;

public class VexViewPacket
{
    [JsonPropertyName("packet_type")] public string PacketType { get; set; } = string.Empty;

    [JsonPropertyName("packet_sub_type")] public string PacketSubType { get; set; } = string.Empty;

    [JsonPropertyName("packet_data")] public string? PacketData { get; set; }
}
