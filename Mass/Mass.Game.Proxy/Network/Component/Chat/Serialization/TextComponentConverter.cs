using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using Mass.Common.Extensions;

namespace Mass.Game.Proxy.Network.Component.Chat.Serialization;

public class TextComponentConverter : JsonConverter<TextComponent>
{
    public override TextComponent Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        using var jsonDocument = JsonDocument.ParseValue(ref reader);
        return FromJson(jsonDocument.RootElement);
    }

    public override void Write(Utf8JsonWriter writer, TextComponent value, JsonSerializerOptions options) =>
        JsonSerializer.Serialize(writer, value, value.GetType(), options);

    private static TextComponent FromJson(JsonElement element)
    {
        return element.ValueKind switch
        {
            JsonValueKind.String => FromString(element.GetString() ?? string.Empty),
            JsonValueKind.Array => FromJsonArray([.. element.EnumerateArray()]),
            JsonValueKind.Object => FromJsonObject(element),
            _ => throw new Exception($"Unsupported JsonValueKind: {element.ValueKind}")
        };
    }

    private static TextComponent FromString(string value)
    {
        return new TextComponentPlainText
        {
            Text = value
        };
    }

    private static TextComponent FromJsonArray(JsonElement[] elements)
    {
        if (elements.Length == 0) return FromString("");
        TextComponent[] array = [.. elements.Select(FromJson)];
        var textComponent = array[0];
        TextComponent[] array2 = [.. array.Skip(1)];
        if (array2.Length == 0) return textComponent;
        textComponent.Extra ??= [];
        textComponent.Extra.AddRange(array2);
        return textComponent;
    }

    private static TextComponent FromJsonObject(JsonElement element)
    {
        if (element.TryGetProperty("", out var value))
        {
            var text = value.GetString();
            if (text != null) return FromString(text);
        }

        return GetTextComponentType(element) switch
        {
            "keybind" => element.Deserialize<TextComponentKeybind>()!,
            "nbt" => element.Deserialize<TextComponentNbtValues>()!,
            "selector" => element.Deserialize<TextComponentEntityNames>()!,
            "translatable" => element.Deserialize<TextComponentTranslatedText>()!,
            "score" => element.Deserialize<TextComponentScoreboardValue>()!,
            _ => element.Deserialize<TextComponentPlainText>()!
        };
    }

    private static string? GetTextComponentType(JsonElement element)
    {
        string? text = null;
        if (element.TryGetProperty("type", out var value)) text = value.GetString();
        if (text == null)
        {
            var array = new (string, string)[6]
            {
                ("text", "text"),
                ("translate", "translatable"),
                ("score", "score"),
                ("selector", "selector"),
                ("keybind", "keybind"),
                ("nbt", "nbt")
            };
            for (var i = 0; i < array.Length; i++)
            {
                var (propertyName, text2) = array[i];
                if (element.HasProperty(propertyName))
                {
                    text = text2;
                    break;
                }
            }
        }

        return text;
    }
}
