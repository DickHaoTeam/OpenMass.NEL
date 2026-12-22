using System;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Mass.Common.Helpers;

public class ReverseOrderedSetJsonConverterFactory : JsonConverterFactory
{
    public override bool CanConvert(Type typeToConvert)
    {
        if (typeToConvert.IsGenericType) return typeToConvert.GetGenericTypeDefinition() == typeof(ReverseOrderedSet<>);
        return false;
    }

    public override JsonConverter? CreateConverter(Type type, JsonSerializerOptions options)
    {
        var type2 = type.GetGenericArguments()[0];
        return (JsonConverter?)Activator.CreateInstance(typeof(ReverseOrderedSetJsonConverter<>).MakeGenericType(type2));
    }
}
