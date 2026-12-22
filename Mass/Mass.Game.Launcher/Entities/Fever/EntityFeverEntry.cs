using System.Text.Json.Serialization;

namespace Mass.Game.Launcher.Entities.Fever;

public class EntityFeverEntry
{
    [JsonPropertyName("name")]
    public required string Name { get; set; }

    [JsonPropertyName("dir")]
    public int Dir { get; set; }

    [JsonPropertyName("index_url_v2")]
    public string? IndexUrl { get; set; }

    [JsonPropertyName("md5")]
    public string? Md5 { get; set; }

    [JsonPropertyName("compress_method")]
    public int CompressMethod { get; set; }
}
