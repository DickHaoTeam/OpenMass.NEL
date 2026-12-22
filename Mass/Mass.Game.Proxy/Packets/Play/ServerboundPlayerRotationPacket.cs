using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Minecraft;
using Mass.Game.Proxy.Network.Interface;
using Mass.Game.Proxy.Network.Packet;

namespace Mass.Game.Proxy.Packets.Play;

[Packet(EnumConnectionState.Play, EnumPacketDirection.Serverbound)]
[PacketVersion(EnumProtocolVersion.V1211, 28)]
[PacketVersion(EnumProtocolVersion.V1206, 28)]
[PacketVersion(EnumProtocolVersion.V1201, 22)]
[PacketVersion(EnumProtocolVersion.V1122, 15)]
[PacketVersion(EnumProtocolVersion.V189, 5)]
[PacketVersion(EnumProtocolVersion.V1710, 5)]
[PacketVersion(EnumProtocolVersion.V1181, 19)]
public class ServerboundPlayerRotationPacket : IPacket, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public ServerboundPlayerRotationPacket(EnumProtocolVersion version)
    {
    }

    public float Yaw { get; set; }

    public float Pitch { get; set; }

    public bool OnGround { get; set; }

    public void Read(IByteBuffer buffer)
    {
        Yaw = buffer.ReadFloat();
        Pitch = buffer.ReadFloat();
        OnGround = buffer.ReadBoolean();
    }

    public void Write(IByteBuffer buffer)
    {
        buffer.WriteFloat(Yaw);
        buffer.WriteFloat(Pitch);
        buffer.WriteBoolean(OnGround);
    }

    public bool Handle(Connection connection)
        => false;
}
