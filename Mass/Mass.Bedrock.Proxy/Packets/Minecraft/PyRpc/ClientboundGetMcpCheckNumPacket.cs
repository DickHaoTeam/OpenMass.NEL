using System.Collections.Generic;
using Mass.Bedrock.Proxy.Minecraft;
using Mass.Bedrock.Proxy.Network.Minecraft.Entities.PyRpc;
using Mass.Bedrock.Proxy.Network.Minecraft.Enums;
using Mass.Bedrock.Proxy.Network.Packet;
using Mass.Bedrock.Proxy.Packets.Minecraft.PyRpc.McpCheck;
using Mass.Common.Extensions;
using Mass.Domain.Mobile.Entities.Game;

namespace Mass.Bedrock.Proxy.Packets.Minecraft.PyRpc;

[PyRpcPacket(EnumPacketDirection.Clientbound, "GetMCPCheckNum")]
public class ClientboundGetMcpCheckNumPacket : PyRpcPacketBase
{
    public string McpData { get; set; } = string.Empty;

    public McpCheckNum McpCheckNum { get; set; } = new();

    public override void Deserialize(List<object> payload)
    {
        McpData = (string)payload[0];
        if (payload[1] is object[] array)
        {
            McpCheckNum.Salt = (string)array[0];
            McpCheckNum.MemCheckList = (object[])array[1];
            McpCheckNum.SecondExtraData = (object[])array[2];
        }
    }

    public override void Serialize(List<object> payload)
    {
        payload.Add(McpData);
        payload.Add(new object[3] { McpCheckNum.Salt, McpCheckNum.MemCheckList, McpCheckNum.SecondExtraData });
    }

    public override bool Handle(Connection connection)
    {
        EntityPatchInfo patchInfo = connection.Proxy.PatchInfo;
        var checkNum = new DynamicMcpLoader(McpData.HexToBytes()).GetCheckNum(McpCheckNum.Salt, patchInfo.EngineVersion, patchInfo.Name, patchInfo.PatchVersion, patchInfo.Platform, patchInfo.Os, connection.LocalPlayerId);
        connection.SendPacket(EnumPacketDirection.Serverbound, new ServerboundPyRpcPacket(new ServerboundSetMcpCheckNumPacket(checkNum)));
        return true;
    }
}
