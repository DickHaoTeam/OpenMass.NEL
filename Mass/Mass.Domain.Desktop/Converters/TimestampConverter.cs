using System;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Mass.Domain.Desktop.Converters;

public class TimestampConverter : JsonConverter<DateTime>
{
    public override DateTime Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        return DateTimeOffset.FromUnixTimeSeconds(reader.TokenType switch
        {
            JsonTokenType.String => long.Parse(reader.GetString()!),
            JsonTokenType.Number => reader.GetInt64(),
            _ => throw new JsonException("Invalid timestamp format."),
        }).LocalDateTime;
    }

    public override void Write(Utf8JsonWriter writer, DateTime value, JsonSerializerOptions options)
    {
        var value2 = new DateTimeOffset(value).ToUnixTimeSeconds();
        writer.WriteNumberValue(value2);
    }
}
