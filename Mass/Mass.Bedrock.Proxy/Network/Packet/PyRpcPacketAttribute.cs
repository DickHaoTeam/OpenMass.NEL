using System;
using Mass.Bedrock.Proxy.Network.Minecraft.Enums;

namespace Mass.Bedrock.Proxy.Network.Packet;

[AttributeUsage(AttributeTargets.Class, AllowMultiple = true)]
public class PyRpcPacketAttribute(EnumPacketDirection direction, string name) : Attribute
{
    public readonly EnumPacketDirection Direction = direction;

    public readonly string Name = name;
}
