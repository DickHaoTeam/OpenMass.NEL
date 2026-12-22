using System;
using Mass.Bedrock.Proxy.Network.Minecraft.Enums;

namespace Mass.Bedrock.Proxy.Network.Packet;

[AttributeUsage(AttributeTargets.Class, AllowMultiple = true)]
public class PacketAttribute(EnumPacketDirection direction, uint id) : Attribute
{
    public readonly EnumPacketDirection Direction = direction;

    public readonly uint Id = id;
}
