using System;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Mass.Game.Proxy.Network.Component.Chat.Serialization;

public class NullableBoolAsNumberJsonConverter : JsonConverter<bool?>
{
    public override bool? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Null) return null;
        if (reader.TokenType == JsonTokenType.Number && reader.TryGetInt32(out var value)) return value != 0;
        if (reader.TokenType == JsonTokenType.String)
        {
            var text = reader.GetString()?.Trim().ToLowerInvariant();
            switch (text)
            {
                case "true":
                    return true;
                case "1":
                    return true;
                default:
                    if (text.Length != 0) goto case null;
                    return null;
                case "false":
                    return false;
                case null:
                    throw new JsonException("无法将字符串 '" + text + "' 转换为 bool?");
                case "0":
                    return false;
            }
        }

        if (reader.TokenType == JsonTokenType.True) return true;
        if (reader.TokenType == JsonTokenType.False) return false;
        throw new JsonException($"无法解析 JSON 布尔值：{reader.TokenType}");
    }

    public override void Write(Utf8JsonWriter writer, bool? value, JsonSerializerOptions options)
    {
        if (value.HasValue)
            writer.WriteNumberValue(value.Value ? 1 : 0);
        else
            writer.WriteNullValue();
    }
}
