using System.Text.Json.Serialization;

namespace Mass.Domain.Desktop.Entities;

public class EntityCppGameClientInfo
{
    [JsonPropertyName("url")]
    public required string Url { get; set; }

    [JsonPropertyName("md5")]
    public required string Md5 { get; set; }
}
