using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Mass.Domain.Mobile.Entities;

public class EntityAuthentication
{
    [JsonPropertyName("chain")]
    public required List<string> Chain { get; set; }
}
