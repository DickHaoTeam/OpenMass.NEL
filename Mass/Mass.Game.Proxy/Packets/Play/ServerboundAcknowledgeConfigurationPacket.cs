using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Minecraft;
using Mass.Game.Proxy.Network.Interface;
using Mass.Game.Proxy.Network.Packet;

namespace Mass.Game.Proxy.Packets.Play;

[PacketVersion(EnumProtocolVersion.V1218, 15)]
[Packet(EnumConnectionState.Play, EnumPacketDirection.Serverbound)]
[PacketVersion(EnumProtocolVersion.V1211, 12)]
[PacketVersion(EnumProtocolVersion.V1206, 12)]
[PacketVersion(EnumProtocolVersion.V1219, 15)]
[PacketVersion(EnumProtocolVersion.V12111, 15)]
public class ServerboundAcknowledgeConfigurationPacket : IPacket, IBufferCodec, IBufferSerializable,
    IBufferDeserializable
{
    public ServerboundAcknowledgeConfigurationPacket(EnumProtocolVersion version)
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
        connection.State = EnumConnectionState.Configuration;
        return false;
    }
}
