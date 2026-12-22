using System;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Mass.Domain.Converters;

public class NestedJsonConverter<T> : JsonConverter<T>
{
    public override T? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType != JsonTokenType.String)
            throw new JsonException($"在反序列化嵌套Json {"T"} 时，无法把 {reader.TokenType} 转为 String");
        return JsonSerializer.Deserialize<T>(reader.GetString()!, options);
    }

    public override void Write(Utf8JsonWriter writer, T value, JsonSerializerOptions options)
    {
        var value2 = JsonSerializer.Serialize(value, typeof(T), options);
        writer.WriteStringValue(value2);
    }
}
