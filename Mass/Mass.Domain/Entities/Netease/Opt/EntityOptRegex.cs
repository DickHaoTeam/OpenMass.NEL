using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Mass.Domain.Entities.Netease.Opt;

public class EntityOptRegex
{
    [JsonPropertyName("intercept")] public required Dictionary<string, string> Intercept { get; set; }

    [JsonPropertyName("nickname")] public required Dictionary<string, string> Nickname { get; set; }

    [JsonPropertyName("remind")] public required Dictionary<string, string> Remind { get; set; }

    [JsonPropertyName("replace")] public required Dictionary<string, string> Replace { get; set; }

    [JsonPropertyName("shield")] public required Dictionary<string, string> Shield { get; set; }
}
