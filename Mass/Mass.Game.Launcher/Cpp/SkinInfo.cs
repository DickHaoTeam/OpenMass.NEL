using System.Text.Json.Serialization;

namespace Mass.Game.Launcher.Cpp;

public class SkinInfo
{
    [JsonPropertyName("skin")]
    public required string SkinPath { get; set; }

    [JsonPropertyName("md5")]
    public required string Md5 { get; set; }

    [JsonPropertyName("slim")]
    public bool IsSlim { get; set; }

    [JsonPropertyName("skin_iid")]
    public string SkinIid { get; set; } = "4689397765936784312";
}
