using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Mass.Common.Helpers;

public class ReverseOrderedSetJsonConverter<T> : JsonConverter<ReverseOrderedSet<T>>
{
    public override ReverseOrderedSet<T> Read(ref Utf8JsonReader reader, Type typeToConvert,
        JsonSerializerOptions options)
    {
        var list = JsonSerializer.Deserialize<List<T>>(ref reader, options);
        ReverseOrderedSet<T> reverseOrderedSet = [];
        if (list != null)
            for (var num = list.Count - 1; num >= 0; num--)
                reverseOrderedSet.Add(list[num]);

        return reverseOrderedSet;
    }

    public override void Write(Utf8JsonWriter writer, ReverseOrderedSet<T> value, JsonSerializerOptions options) =>
        JsonSerializer.Serialize(writer, value.InternalList, options);
}
