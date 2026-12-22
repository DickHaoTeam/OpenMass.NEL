using System.Text.Json.Serialization;

namespace Mass.Domain.Entities.Netease;

public class Entity<T> : EntityResponse
{
    [JsonPropertyName("entity")] public T? Data { get; set; }
}
