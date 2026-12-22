using System;
using System.Collections.Generic;
using Mass.Bedrock.Proxy.Network.Minecraft.Enums;
using Mass.Bedrock.Proxy.Network.Packet;

namespace Mass.Bedrock.Proxy.Packets.Minecraft.PyRpc;

[PyRpcPacket(EnumPacketDirection.Serverbound, "SetMCPCheckNum")]
public class ServerboundSetMcpCheckNumPacket : PyRpcPacketBase
{
    public object[] McpData { get; set; } = [];

    public ServerboundSetMcpCheckNumPacket()
    {
    }

    public ServerboundSetMcpCheckNumPacket(object[] mcpData)
        : this()
    {
        McpData = mcpData;
    }

    public override void Deserialize(List<object> payload)
    {
        McpData = (object[])payload[0];
    }

    public override void Serialize(List<object> payload)
    {
        payload.Add(McpData);
    }
}
