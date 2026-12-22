using System;
using System.Text.Json.Serialization;

namespace Mass.Game.Launcher.Cpp;

public class ResultInfo
{
    [JsonPropertyName("a")]
    public bool A { get; set; } = true;

    [JsonPropertyName("b")]
    public string B { get; set; } = "";

    [JsonPropertyName("c")]
    public Exception? C { get; set; }
}
