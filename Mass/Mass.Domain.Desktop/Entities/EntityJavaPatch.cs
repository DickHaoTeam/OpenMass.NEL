using System.Text.Json.Serialization;

namespace Mass.Domain.Desktop.Entities;

public class EntityJavaPatch
{
    [JsonPropertyName("size")]
    public long Size { get; set; }

    [JsonPropertyName("url")]
    public string Url { get; set; } = string.Empty;

    [JsonPropertyName("md5")]
    public string Md5 { get; set; } = string.Empty;
}
