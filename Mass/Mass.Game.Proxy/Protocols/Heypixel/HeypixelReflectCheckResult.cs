using System.Linq;
using System.Text.Json.Serialization;

namespace Mass.Game.Proxy.Protocols.Heypixel;

public class HeypixelReflectCheckResult
{
    public HeypixelReflectCheckResult()
    {
    }

    public HeypixelReflectCheckResult(string value)
        : this(value.Aggregate(0, (hash, c) => 31 * hash + c), value)
    {
    }

    public HeypixelReflectCheckResult(int hashCode, string value)
    {
        HashCode = hashCode;
        Value = value;
    }

    [JsonPropertyName("hashCode")] public int HashCode { get; set; }

    [JsonPropertyName("value")] public string Value { get; set; } = string.Empty;
}
