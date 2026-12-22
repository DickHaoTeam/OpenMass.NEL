using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Mass.Domain.Desktop.Converters;

public class SingleOrArrayConverter<T> : JsonConverter<List<T>>
{

    public override List<T> Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions? options)
    {
        List<T> list = [];
        if (reader.TokenType == JsonTokenType.StartArray)
        {
            while (reader.Read() && reader.TokenType != JsonTokenType.EndArray)
            {
                list.Add(JsonSerializer.Deserialize<T>(ref reader, options)!);
            }
        }
        else
        {
            list.Add(JsonSerializer.Deserialize<T>(ref reader, options)!);
        }
        return list;
    }

    public override void Write(Utf8JsonWriter writer, List<T> value, JsonSerializerOptions options)
    {
        if (value != null && value.Count > 0)
        {
            JsonSerializer.Serialize(writer, value[0], options);
        }
        else
        {
            writer.WriteNullValue();
        }
    }

}
