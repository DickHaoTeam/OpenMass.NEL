using System;
using System.Reflection;
using System.Text.RegularExpressions;
using Mass.Game.Proxy.Network.Packet;

namespace Mass.Game.Proxy.Extensions;

public static class PacketExtensions
{
    public static string GetStorage(this IPacket packet, bool hasState = true)
    {
        var attribute = packet.GetAttribute();
        return (hasState ? attribute.State.ToString().ToLowerInvariant() + "/" : "") +
               attribute.Direction.ToString().ToLowerInvariant() + "/minecraft:" + packet.GetIdentifier();
    }

    public static string GetIdentifier(this IPacket packet) => Regex
        .Replace(
            Regex.Replace(
                packet.GetType().Name.Replace("Clientbound", "").Replace("Serverbound", "").Replace("Packet", ""),
                "([a-z0-9])([A-Z])", "$1_$2"), "([A-Z]+)([A-Z][a-z])", "$1_$2").ToLower();

    public static PacketAttribute GetAttribute(this IPacket packet)
        => packet.GetType().GetCustomAttribute<PacketAttribute>() ?? throw new NullReferenceException();
}
