using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Minecraft;
using Mass.Game.Proxy.Network;
using Mass.Game.Proxy.Network.Interface;
using Mass.Game.Proxy.Network.Nbt;
using Mass.Game.Proxy.Network.Packet;

namespace Mass.Game.Proxy.Packets.Configuration;

[PacketVersion(EnumProtocolVersion.V1218, 8)]
[PacketVersion(EnumProtocolVersion.V1219, 8)]
[PacketVersion(EnumProtocolVersion.V12111, 8)]
[Packet(EnumConnectionState.Configuration, EnumPacketDirection.Serverbound)]
public class ServerboundCustomClickActionPacket(EnumProtocolVersion version)
    : IPacket, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public string Id { get; set; } = string.Empty;

    public NbtTag? Payload { get; set; }

    public void Read(IByteBuffer buffer)
    {
        Id = buffer.ReadString();
        Payload = buffer.ReadNbtTag(version);
    }

    public void Write(IByteBuffer buffer)
    {
        buffer.WriteString(Id);
        buffer.WriteNbtTag(Payload, version);
    }

    public bool Handle(Connection connection)
        => false;
}
