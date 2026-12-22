using System.Text.Json.Serialization;

namespace Mass.Game.Proxy.Protocols.Hyt.VexView;

public class VexViewGuiPacket
{
    [JsonPropertyName("base")] public string Base { get; set; } = string.Empty;
}
