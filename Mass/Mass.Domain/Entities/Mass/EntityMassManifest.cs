using System.Text.Json.Serialization;

namespace Mass.Domain.Entities.Mass;

public class EntityMassManifest
{
    [JsonPropertyName("app_version")] public required string AppVersion { get; set; }

    [JsonPropertyName("update_type")] public required string UpdateType { get; set; }

    [JsonPropertyName("update_url")] public required string UpdateUrl { get; set; }

    [JsonPropertyName("changelog")] public required string Changelog { get; set; }

    [JsonPropertyName("install_dir")] public required string InstallDir { get; set; }

    [JsonPropertyName("app_name")] public required string AppName { get; set; }

    [JsonPropertyName("cache_dir")] public required string CacheDir { get; set; }

    [JsonPropertyName("create_shortcut")] public required bool CreateShortcut { get; set; }
}
