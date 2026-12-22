using System.Text.Json.Serialization;

namespace Mass.Bedrock.Proxy.Network.Minecraft.Entities;

public class PersonaPiece
{
    [JsonPropertyName("IsDefault")]
    public bool IsDefault { get; set; }

    [JsonPropertyName("PackId")]
    public string PackId { get; set; } = string.Empty;

    [JsonPropertyName("PieceId")]
    public string PieceId { get; set; } = string.Empty;

    [JsonPropertyName("PieceType")]
    public string PieceType { get; set; } = string.Empty;

    [JsonPropertyName("ProductId")]
    public string ProductId { get; set; } = string.Empty;
}
