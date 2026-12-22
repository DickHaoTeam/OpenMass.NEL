using System.Text.Json.Serialization;

namespace Mass.Game.Launcher.Entities.Fever;

public class EntityFeverAppVersion
{
    [JsonPropertyName("version_code")]
    public required string VersionCode { get; set; }

    [JsonPropertyName("app_content_id")]
    public required int AppContentId { get; set; }
}
