using System.Text.Json.Serialization;

namespace Mass.Bedrock.Proxy.Network.Minecraft.Entities;

public class AnimatedImageData
{
    [JsonPropertyName("AnimationExpression")]
    public int AnimationExpression { get; set; }

    [JsonPropertyName("Frames")]
    public double Frames { get; set; } = 1.0;

    [JsonPropertyName("Image")]
    public string Image { get; set; } = "";

    [JsonPropertyName("ImageHeight")]
    public int ImageHeight { get; set; } = 64;

    [JsonPropertyName("ImageWidth")]
    public int ImageWidth { get; set; } = 32;

    [JsonPropertyName("Type")]
    public int Type { get; set; }
}
