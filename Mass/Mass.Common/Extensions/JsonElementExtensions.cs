using System.Text.Json;

namespace Mass.Common.Extensions;

public static class JsonElementExtensions
{
    public static bool HasProperty(this JsonElement element, string propertyName) =>
        element.TryGetProperty(propertyName, out var value);
}
