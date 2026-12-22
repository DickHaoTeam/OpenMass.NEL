using System.Collections.Generic;
using Mass.Bedrock.Proxy.Network.Minecraft.Enums;
using Mass.Bedrock.Proxy.Network.Packet;

namespace Mass.Bedrock.Proxy.Packets.Minecraft.PyRpc;

[PyRpcPacket(EnumPacketDirection.Clientbound, "C2SHeartBeat")]
public class ServerboundHeartBeatPacket : PyRpcPacketBase
{
    public Dictionary<object, object> Content { get; set; } = [];

    public ServerboundHeartBeatPacket()
    {
    }

    public ServerboundHeartBeatPacket(Dictionary<object, object> content)
        : this()
    {
        Content = content;
    }

    public override void Deserialize(List<object> payload)
    {
        Content = (Dictionary<object, object>)payload[0];
    }

    public override void Serialize(List<object> payload)
    {
        payload.Add(Content);
    }
}
