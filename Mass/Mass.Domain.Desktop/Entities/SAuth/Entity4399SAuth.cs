using System.Text.Json.Serialization;
using Mass.Domain.Converters;

namespace Mass.Domain.Desktop.Entities.SAuth;

public class Entity4399SAuth : EntitySAuth
{
    [JsonPropertyName("realname")]
    [JsonConverter(typeof(NestedJsonConverter<EntitySAuthRealNameInfo>))]
    public EntitySAuthRealNameInfo RealName { get; set; } = new();

    [JsonPropertyName("timestamp")]
    public required string Timestamp { get; set; }

    [JsonPropertyName("userid")]
    public required string UserId { get; set; }

    public Entity4399SAuth()
    {
        SdkVersion = "1.0.0";
        LoginChannel = "4399pc";
        AppChannel = "4399pc";
    }
}
