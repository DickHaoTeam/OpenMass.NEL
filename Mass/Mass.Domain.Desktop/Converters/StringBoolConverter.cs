using System;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Mass.Domain.Desktop.Converters;

public sealed class StringBoolConverter : JsonConverter<bool>
{
    public override bool Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        return reader.TokenType switch
        {
            JsonTokenType.String => ReadString(reader.GetString()),
            JsonTokenType.Number => ReadNumber(ref reader),
            JsonTokenType.True => true,
            JsonTokenType.False => false,
            _ => throw new JsonException($"Cannot convert token type '{reader.TokenType}' to bool."),
        };
    }

    public override void Write(Utf8JsonWriter writer, bool value, JsonSerializerOptions options)
    {
        writer.WriteBooleanValue(value);
    }

    private static bool ReadNumber(ref Utf8JsonReader reader)
    {
        if (reader.TryGetInt64(out var value))
        {
            return value != 0;
        }
        throw new JsonException("Invalid numeric value for boolean.");
    }

    private static bool ReadString(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new JsonException("Empty string is not a valid boolean value.");
        }
        var trimmed = value.Trim();
        if (bool.TryParse(trimmed, out var result))
        {
            return result;
        }
        return trimmed.ToLowerInvariant() switch
        {
            "1" or "y" or "yes" or "on" => true,
            "0" or "n" or "no" or "off" => false,
            _ => throw new JsonException($"Invalid boolean string value '{trimmed}'."),
        };
    }
}
