using Mass.Bedrock.Proxy.Network;
using Mass.Bedrock.Proxy.Network.Minecraft.Enums;
using Mass.Bedrock.Proxy.Network.Packet;

namespace Mass.Bedrock.Proxy.Packets.Minecraft;

[Packet(EnumPacketDirection.Serverbound, 200u)]
public class ServerboundPyRpcPacket : PyRpcPacket
{
    public override EnumPacketDirection Direction => EnumPacketDirection.Serverbound;

    public ServerboundPyRpcPacket()
    {
    }

    public ServerboundPyRpcPacket(PyRpcPacketBase packet)
        : this()
    {
        Data = Mass.Bedrock.Proxy.Network.PyRpc.Serialize(packet);
        OpType = 98247598u;
    }
}
