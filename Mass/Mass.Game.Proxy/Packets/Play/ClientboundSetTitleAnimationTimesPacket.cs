using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Minecraft;
using Mass.Game.Proxy.Network.Interface;
using Mass.Game.Proxy.Network.Packet;

namespace Mass.Game.Proxy.Packets.Play;

[Packet(EnumConnectionState.Play, EnumPacketDirection.Clientbound)]
[PacketVersion(EnumProtocolVersion.V12111, 113)]
[PacketVersion(EnumProtocolVersion.V1206, 102)]
public class ClientboundSetTitleAnimationTimesPacket : IPacket, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public ClientboundSetTitleAnimationTimesPacket(EnumProtocolVersion version)
    {
    }

    public int FadeIn { get; set; }

    public int Stay { get; set; }

    public int FadeOut { get; set; }

    public void Read(IByteBuffer buffer)
    {
        FadeIn = buffer.ReadInt();
        Stay = buffer.ReadInt();
        FadeOut = buffer.ReadInt();
    }

    public void Write(IByteBuffer buffer)
    {
        buffer.WriteInt(FadeIn);
        buffer.WriteInt(Stay);
        buffer.WriteInt(FadeOut);
    }

    public bool Handle(Connection connection)
        => false;
}
