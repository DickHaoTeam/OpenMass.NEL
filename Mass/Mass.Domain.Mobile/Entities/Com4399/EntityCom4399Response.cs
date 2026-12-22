using System.Text.Json.Serialization;

namespace Mass.Domain.Mobile.Entities.Com4399;

public class EntityCom4399Response<T>
{

    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    [JsonPropertyName("code")]
    public int Code { get; set; }

    [JsonPropertyName("message")]
    public string Message { get; set; } = string.Empty;

    [JsonPropertyName("result")]
    public T? Result { get; set; }

}
