using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Minecraft;
using Mass.Game.Proxy.Network;
using Mass.Game.Proxy.Network.Interface;
using Mass.Game.Proxy.Network.Packet;

namespace Mass.Game.Proxy.Packets.Login;

[PacketVersion(EnumProtocolVersion.V1206, 3)]
[PacketVersion(EnumProtocolVersion.V1181, 3)]
[PacketVersion(EnumProtocolVersion.V1218, 3)]
[PacketVersion(EnumProtocolVersion.V1219, 3)]
[PacketVersion(EnumProtocolVersion.V12111, 3)]
[Packet(EnumConnectionState.Login, EnumPacketDirection.Clientbound)]
[PacketVersion(EnumProtocolVersion.V1122, 3)]
[PacketVersion(EnumProtocolVersion.V189, 3)]
[PacketVersion(EnumProtocolVersion.V1201, 3)]
[PacketVersion(EnumProtocolVersion.V1211, 3)]
public class ClientboundSetCompressionPacket : IPacket, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public ClientboundSetCompressionPacket(EnumProtocolVersion version)
    {
    }

    public int Threshold { get; set; }

    public void Read(IByteBuffer buffer) => Threshold = buffer.ReadVarInt();

    public void Write(IByteBuffer buffer) => buffer.WriteVarInt(Threshold);

    public bool Handle(Connection connection)
    {
        connection.SetupCompression(Threshold);
        return true;
    }
}
