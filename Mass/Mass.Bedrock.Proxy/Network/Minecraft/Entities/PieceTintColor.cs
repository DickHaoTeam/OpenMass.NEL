using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Mass.Bedrock.Proxy.Network.Minecraft.Entities;

public class PieceTintColor
{
    [JsonPropertyName("Colors")]
    public List<string> Colors { get; set; } = [];

    [JsonPropertyName("PieceType")]
    public string PieceType { get; set; } = string.Empty;
}
