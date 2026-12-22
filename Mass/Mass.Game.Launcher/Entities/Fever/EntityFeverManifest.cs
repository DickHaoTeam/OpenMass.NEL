using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Mass.Game.Launcher.Entities.Fever;

public class EntityFeverManifest
{
    [JsonPropertyName("files")]
    public required List<EntityFeverEntry> Files { get; set; }
}
