using System;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using Mass.Game.Proxy.Network.Nbt;

namespace Mass.Game.Proxy.Network.Converters;

public class NbtTagConverter : JsonConverter<NbtTag>
{
    public override NbtTag Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        using var jsonDocument = JsonDocument.ParseValue(ref reader);
        return ReadTag(jsonDocument.RootElement);
    }

    public override void Write(Utf8JsonWriter writer, NbtTag value, JsonSerializerOptions options) =>
        JsonSerializer.Serialize(writer, JsonSerializer.Deserialize<object>(value.ToJson()), options);

    private static NbtTag ReadTag(JsonElement element)
    {
        return element.ValueKind switch
        {
            JsonValueKind.True => new NbtTagByte(1),
            JsonValueKind.False => new NbtTagByte(0),
            JsonValueKind.Array => ReadArray(element),
            JsonValueKind.Null => throw new JsonException("Null cannot be converted to NbtTag."),
            JsonValueKind.Number => ReadNumber(element),
            JsonValueKind.Object => new NbtTagCompound
            {
                TagDictionary = element.EnumerateObject()
                    .ToDictionary(property => property.Name, property => ReadTag(property.Value))
            },
            JsonValueKind.String => new NbtTagString(element.GetString() ?? string.Empty),
            _ => throw new JsonException($"Unsupported JSON token for NbtTag: {element.ValueKind}.")
        };
    }

    private static NbtTag ReadArray(JsonElement element)
    {
        JsonElement[] array = [.. element.EnumerateArray()];
        if (array.Length == 0) return new NbtTagList();
        if (array.All(item => item.ValueKind == JsonValueKind.Number && item.TryGetInt32(out _)))
            return new NbtTagIntArray(array.Select(item => item.GetInt32()));
        if (array.All(item => item.ValueKind == JsonValueKind.Number && item.TryGetInt64(out _)))
            return new NbtTagLongArray(array.Select(item => item.GetInt64()));
        return new NbtTagList
        {
            TagList = [.. array.Select(ReadTag)]
        };
    }

    private static NbtTag ReadNumber(JsonElement element)
    {
        if (element.TryGetInt32(out var value)) return new NbtTagInt(value);
        if (element.TryGetInt64(out var value2)) return new NbtTagLong(value2);
        if (element.TryGetDouble(out var value3)) return new NbtTagDouble(value3);
        throw new JsonException($"Unsupported numeric value for NbtTag: {element}.");
    }
}
