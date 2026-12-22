using System;
using System.Text.Json.Serialization;
using Mass.Game.Proxy.Network.Component;
using Mass.Game.Proxy.Network.Component.Chat;
using Mass.Game.Proxy.Network.Status.Converters;

namespace Mass.Game.Proxy.Network.Status;

public class ServerStatus
{
    [JsonPropertyName("description")] public required TextComponent Description { get; set; }

    [JsonPropertyName("players")] public Players? Players { get; set; }

    [JsonPropertyName("version")] public Version? Version { get; set; }

    [JsonConverter(typeof(FaviconConverter))]
    [JsonPropertyName("favicon")]
    public Favicon? Favicon { get; set; }

    public override string ToString()
        => ComponentSerializer.Serialize(this);

    public static ServerStatus? FromJson(string json)
    {
        try
        {
            return ComponentSerializer.Deserialize<ServerStatus>(json);
        }
        catch (Exception exception)
        {
            GameProxy.Logger.Error(exception, "Failed to parse server status from JSON: '{Json}'.", json);
        }

        return null;
    }
}
