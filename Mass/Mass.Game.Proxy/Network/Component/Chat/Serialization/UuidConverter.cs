using System;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Mass.Game.Proxy.Network.Component.Chat.Serialization;

public class UuidConverter : JsonConverter<Guid>
{
    public override Guid Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        switch (reader.TokenType)
        {
            default:
                throw new JsonException($"Unsupported UUID format: {reader.TokenType}");
            case JsonTokenType.StartArray:
                {
                    var array = new int[4];
                    var num = 0;
                    while (true)
                    {
                        if (reader.Read() && reader.TokenType != JsonTokenType.EndArray)
                        {
                            if (num >= 4) break;
                            array[num++] = reader.TokenType switch
                            {
                                JsonTokenType.Number => reader.GetInt32(),
                                JsonTokenType.True => 1,
                                JsonTokenType.False => 0,
                                _ => throw new JsonException($"Invalid UUID array element type: {reader.TokenType}")
                            };
                            continue;
                        }

                        if (num != 4) throw new JsonException("UUID array must have exactly 4 elements");
                        var array2 = new byte[16];
                        for (var i = 0; i < 4; i++)
                        {
                            var bytes = BitConverter.GetBytes(array[i]);
                            if (BitConverter.IsLittleEndian) Array.Reverse(bytes);
                            Array.Copy(bytes, 0, array2, i * 4, 4);
                        }

                        return new Guid(array2);
                    }

                    throw new JsonException("UUID array must have exactly 4 elements");
                }
            case JsonTokenType.String:
                {
                    var text = reader.GetString();
                    if (Guid.TryParse(text, out var result)) return result;
                    throw new JsonException("Invalid UUID string: " + text);
                }
        }
    }

    public override void Write(Utf8JsonWriter writer, Guid value, JsonSerializerOptions options) =>
        writer.WriteStringValue(value.ToString());
}
