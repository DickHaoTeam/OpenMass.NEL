using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Minecraft;
using Mass.Game.Proxy.Network.Interface;
using Mass.Game.Proxy.Network.Packet;

namespace Mass.Game.Proxy.Packets.Play;

[Packet(EnumConnectionState.Play, EnumPacketDirection.Serverbound)]
[PacketVersion(EnumProtocolVersion.V1206, 16)]
[PacketVersion(EnumProtocolVersion.V1201, 13)]
[PacketVersion(EnumProtocolVersion.V1181, 10)]
[PacketVersion(EnumProtocolVersion.V1122, 9)]
[PacketVersion(EnumProtocolVersion.V189, 14)]
[PacketVersion(EnumProtocolVersion.V1211, 16)]
[PacketVersion(EnumProtocolVersion.V1710, 14)]
public class ServerboundCloseWindowPacket : IPacket, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public ServerboundCloseWindowPacket(EnumProtocolVersion version)
    {
    }

    public byte WindowId { get; set; }

    public void Read(IByteBuffer buffer) => WindowId = buffer.ReadByte();

    public void Write(IByteBuffer buffer) => buffer.WriteByte(WindowId);

    public bool Handle(Connection connection)
        => false;
}
