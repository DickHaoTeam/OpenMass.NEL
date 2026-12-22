using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Minecraft;
using Mass.Game.Proxy.Network.Interface;
using Mass.Game.Proxy.Network.Packet;

namespace Mass.Game.Proxy.Packets.Play;

[PacketVersion(EnumProtocolVersion.V1181, 19)]
[PacketVersion(EnumProtocolVersion.V189, 46)]
[PacketVersion(EnumProtocolVersion.V1122, 18)]
[PacketVersion(EnumProtocolVersion.V1201, 17)]
[PacketVersion(EnumProtocolVersion.V1206, 18)]
[PacketVersion(EnumProtocolVersion.V1211, 18)]
[Packet(EnumConnectionState.Play, EnumPacketDirection.Clientbound)]
[PacketVersion(EnumProtocolVersion.V1710, 46)]
public class ClientboundCloseWindowPacket : IPacket, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public ClientboundCloseWindowPacket(EnumProtocolVersion version)
    {
    }

    public byte WindowId { get; set; }

    public void Read(IByteBuffer buffer) => WindowId = buffer.ReadByte();

    public void Write(IByteBuffer buffer) => buffer.WriteByte(WindowId);

    public bool Handle(Connection connection)
        => false;
}
