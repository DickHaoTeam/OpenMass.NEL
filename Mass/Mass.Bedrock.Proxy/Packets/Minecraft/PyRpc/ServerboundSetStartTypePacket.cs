using System.Collections.Generic;
using Mass.Bedrock.Proxy.Network.Minecraft.Enums;
using Mass.Bedrock.Proxy.Network.Packet;

namespace Mass.Bedrock.Proxy.Packets.Minecraft.PyRpc;

[PyRpcPacket(EnumPacketDirection.Serverbound, "SetStartType")]
public class ServerboundSetStartTypePacket : PyRpcPacketBase
{
    public string Content = string.Empty;

    public ServerboundSetStartTypePacket()
    {
    }

    public ServerboundSetStartTypePacket(string content)
        : this()
    {
        Content = content;
    }

    public override void Deserialize(List<object> payload)
    {
        Content = (string)payload[0];
    }

    public override void Serialize(List<object> payload)
    {
        payload.Add(Content);
    }
}
