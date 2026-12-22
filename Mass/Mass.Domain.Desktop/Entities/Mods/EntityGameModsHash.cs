using System;
using System.Text.Json.Serialization;

namespace Mass.Domain.Desktop.Entities.Mods;

public class EntityGameModsHash
{
    [JsonPropertyName("mods")]
    public EntityGameModHash[] Mods { get; set; } = [];
}
