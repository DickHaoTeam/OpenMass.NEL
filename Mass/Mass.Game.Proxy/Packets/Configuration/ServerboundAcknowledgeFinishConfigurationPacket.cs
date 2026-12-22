using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Minecraft;
using Mass.Game.Proxy.Network.Interface;
using Mass.Game.Proxy.Network.Packet;

namespace Mass.Game.Proxy.Packets.Configuration;

[PacketVersion(EnumProtocolVersion.V1206, 3)]
[Packet(EnumConnectionState.Configuration, EnumPacketDirection.Serverbound)]
[PacketVersion(EnumProtocolVersion.V12111, 3)]
[PacketVersion(EnumProtocolVersion.V1211, 3)]
[PacketVersion(EnumProtocolVersion.V1219, 3)]
[PacketVersion(EnumProtocolVersion.V1218, 3)]
public class ServerboundAcknowledgeFinishConfigurationPacket : IPacket, IBufferCodec, IBufferSerializable,
    IBufferDeserializable
{
    public ServerboundAcknowledgeFinishConfigurationPacket(EnumProtocolVersion version)
    {
    }

    public void Read(IByteBuffer buffer)
    {
    }

    public void Write(IByteBuffer buffer)
    {
    }

    public bool Handle(Connection connection)
    {
        connection.State = EnumConnectionState.Play;
        return false;
    }
}
