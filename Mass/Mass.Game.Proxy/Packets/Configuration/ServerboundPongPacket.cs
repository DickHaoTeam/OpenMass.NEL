using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Minecraft;
using Mass.Game.Proxy.Network.Interface;
using Mass.Game.Proxy.Network.Packet;

namespace Mass.Game.Proxy.Packets.Configuration;

[Packet(EnumConnectionState.Configuration, EnumPacketDirection.Serverbound)]
[PacketVersion(EnumProtocolVersion.V1219, 5)]
[PacketVersion(EnumProtocolVersion.V12111, 5)]
[PacketVersion(EnumProtocolVersion.V1218, 5)]
[PacketVersion(EnumProtocolVersion.V1211, 5)]
[PacketVersion(EnumProtocolVersion.V1206, 5)]
public class ServerboundPongPacket : IPacket, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public ServerboundPongPacket(EnumProtocolVersion version)
    {
    }

    public int Id { get; set; }

    public void Read(IByteBuffer buffer) => Id = buffer.ReadInt();

    public void Write(IByteBuffer buffer) => buffer.WriteInt(Id);

    public bool Handle(Connection connection)
        => false;
}
