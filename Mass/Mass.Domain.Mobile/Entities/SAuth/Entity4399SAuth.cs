using System.Text.Json.Serialization;
using Mass.Domain.Converters;
using Mass.Domain.Mobile.Entities.Game;

namespace Mass.Domain.Mobile.Entities.SAuth;

public class Entity4399SAuth : EntitySAuth
{
    [JsonIgnore]
    public override EntityPatchInfo PatchInfo => EntityPatchInfo.Com4399;

    [JsonPropertyName("aim_info")]
    [JsonConverter(typeof(NestedJsonConverter<EntitySAuthAimInfo>))]
    public EntitySAuthAimInfo AimInfo { get; set; } = new();

    [JsonConverter(typeof(NestedJsonConverter<EntitySAuthRealName>))]
    [JsonPropertyName("realname")]
    public EntitySAuthRealName RealName { get; set; } = new();

    [JsonPropertyName("source_app_channel")]
    public string SourceAppChannel { get; set; } = "4399com";

    [JsonPropertyName("source_platform")]
    public string SourcePlatform { get; set; } = "ad";

    [JsonPropertyName("step")]
    public string Step { get; set; } = "-908090169";

    [JsonPropertyName("step2")]
    public string Step2 { get; set; } = "1074089330";
}
