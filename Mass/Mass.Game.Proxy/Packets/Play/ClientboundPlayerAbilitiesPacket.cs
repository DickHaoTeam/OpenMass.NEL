using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Minecraft;
using Mass.Game.Proxy.Network.Interface;
using Mass.Game.Proxy.Network.Packet;

namespace Mass.Game.Proxy.Packets.Play;

[PacketVersion(EnumProtocolVersion.V12111, 62)]
[Packet(EnumConnectionState.Play, EnumPacketDirection.Clientbound)]
[PacketVersion(EnumProtocolVersion.V1206, 56)]
public class ClientboundPlayerAbilitiesPacket : IPacket, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public ClientboundPlayerAbilitiesPacket(EnumProtocolVersion version)
    {
    }

    public EnumPlayerAbilityFlags Flags { get; set; }

    public float FlyingSpeed { get; set; }

    public float WalkingSpeed { get; set; }

    public void Read(IByteBuffer buffer)
    {
        Flags = (EnumPlayerAbilityFlags)buffer.ReadByte();
        FlyingSpeed = buffer.ReadFloat();
        WalkingSpeed = buffer.ReadFloat();
    }

    public void Write(IByteBuffer buffer)
    {
        buffer.WriteByte((int)Flags);
        buffer.WriteFloat(FlyingSpeed);
        buffer.WriteFloat(WalkingSpeed);
    }

    public bool Handle(Connection connection)
        => false;
}
