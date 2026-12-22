using System.Collections.Generic;
using System.Linq;
using Mass.Bedrock.Proxy.Minecraft;
using Mass.Bedrock.Proxy.Network.Minecraft.Enums;
using Mass.Bedrock.Proxy.Network.Packet;

namespace Mass.Bedrock.Proxy.Packets.Minecraft.PyRpc;

[PyRpcPacket(EnumPacketDirection.Clientbound, "S2CHeartBeat")]
public class ClientboundHeartBeatPacket : PyRpcPacketBase
{
    public Dictionary<object, object> Content { get; set; } = [];

    public override void Deserialize(List<object> payload)
    {
        Content = (Dictionary<object, object>)payload[0];
    }

    public override void Serialize(List<object> payload)
    {
        payload.Add(Content);
    }

    public override bool Handle(Connection connection)
    {
        var dictionary = Content.ToDictionary();
        if (dictionary.ContainsKey("is_64"))
        {
            dictionary["is_64"] = "true";
        }
        if (dictionary.ContainsKey("is_android"))
        {
            dictionary["is_android"] = connection.Proxy.PatchInfo.Name == "android";
        }
        if (dictionary.ContainsKey("os_name"))
        {
            dictionary["os_name"] = connection.Proxy.PatchInfo.Name;
        }
        connection.SendPacket(EnumPacketDirection.Serverbound, new ServerboundPyRpcPacket(new ServerboundHeartBeatPacket(dictionary)));
        return true;
    }
}
