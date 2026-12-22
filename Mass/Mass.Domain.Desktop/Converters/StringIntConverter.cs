using System;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Mass.Domain.Desktop.Converters;

public sealed class StringIntConverter : JsonConverter<int>
{
    public override int Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        JsonTokenType tokenType = reader.TokenType;
        if (tokenType == JsonTokenType.String)
        {
            return (int)ParseString(reader.GetString());
        }
        if (tokenType != JsonTokenType.Number || !reader.TryGetInt32(out var value))
        {
            throw new JsonException($"Cannot convert token type '{reader.TokenType}' to int.");
        }
        return value;
    }

    public override void Write(Utf8JsonWriter writer, int value, JsonSerializerOptions options)
    {
        writer.WriteNumberValue(value);
    }

    private static uint ParseString(object? value)
    {
        if (string.IsNullOrWhiteSpace((string?)value) || !int.TryParse(((string)value).Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var result))
        {
            throw new JsonException("Invalid integer string value '" + (string?)value + "'.");
        }
        return (uint)result;
    }
}
