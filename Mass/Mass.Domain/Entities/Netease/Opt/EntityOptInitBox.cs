using System.Text.Json.Serialization;

namespace Mass.Domain.Entities.Netease.Opt;

public class EntityOptInitBox
{
    [JsonPropertyName("nlp")] public bool Nlp { get; set; }

    [JsonPropertyName("url_one_z_a")] public string UrlOneZa { get; set; } = string.Empty;

    [JsonPropertyName("url_one_z")] public string UrlOneZ { get; set; } = string.Empty;

    [JsonPropertyName("drpf")] public string DRpf { get; set; } = string.Empty;

    [JsonPropertyName("rstr")] public string RStr { get; set; } = string.Empty;

    [JsonPropertyName("url")] public string Url { get; set; } = string.Empty;

    [JsonPropertyName("f2h")] public bool F2H { get; set; }

    [JsonPropertyName("url_one")] public string UrlOne { get; set; } = string.Empty;

    [JsonPropertyName("lu")] public bool Lu { get; set; }

    [JsonPropertyName("sig")] public bool Sig { get; set; }

    [JsonPropertyName("mode")] public string Mode { get; set; } = string.Empty;

    [JsonPropertyName("gid")] public string Gid { get; set; } = string.Empty;

    [JsonPropertyName("t2s")] public bool T2S { get; set; }

    [JsonPropertyName("un")] public bool Un { get; set; }
}
