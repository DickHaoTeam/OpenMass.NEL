using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Minecraft;
using Mass.Game.Proxy.Network.Interface;
using Mass.Game.Proxy.Network.Packet;

namespace Mass.Game.Proxy.Packets.Play;

[PacketVersion(EnumProtocolVersion.V1211, 29)]
[Packet(EnumConnectionState.Play, EnumPacketDirection.Serverbound)]
[PacketVersion(EnumProtocolVersion.V1710, 3)]
[PacketVersion(EnumProtocolVersion.V189, 3)]
[PacketVersion(EnumProtocolVersion.V1122, 12)]
[PacketVersion(EnumProtocolVersion.V1181, 20)]
[PacketVersion(EnumProtocolVersion.V1201, 23)]
[PacketVersion(EnumProtocolVersion.V1206, 29)]
public class ServerboundPlayerOnGroundPacket : IPacket, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public ServerboundPlayerOnGroundPacket(EnumProtocolVersion version)
    {
    }

    public bool OnGround { get; set; }

    public void Read(IByteBuffer buffer) => OnGround = buffer.ReadBoolean();

    public void Write(IByteBuffer buffer) => buffer.WriteBoolean(OnGround);

    public bool Handle(Connection connection)
        => false;
}
