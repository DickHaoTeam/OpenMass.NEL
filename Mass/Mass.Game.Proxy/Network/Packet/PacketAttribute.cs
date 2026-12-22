using System;
using Mass.Game.Proxy.Enums;

namespace Mass.Game.Proxy.Network.Packet;

[AttributeUsage(AttributeTargets.Class)]
public class PacketAttribute(EnumConnectionState state, EnumPacketDirection direction) : Attribute
{
    public readonly EnumPacketDirection Direction = direction;
    public readonly EnumConnectionState State = state;
}
