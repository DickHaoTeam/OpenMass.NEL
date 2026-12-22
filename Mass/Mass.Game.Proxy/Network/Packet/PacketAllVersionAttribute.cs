using System;

namespace Mass.Game.Proxy.Network.Packet;

[AttributeUsage(AttributeTargets.Class)]
public class PacketAllVersionAttribute(int id) : Attribute
{
    public readonly int Id = id;
}
