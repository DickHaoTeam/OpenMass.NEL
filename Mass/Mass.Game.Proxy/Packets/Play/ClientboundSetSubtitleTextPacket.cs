using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Minecraft;
using Mass.Game.Proxy.Network.Interface;
using Mass.Game.Proxy.Network.Nbt;
using Mass.Game.Proxy.Network.Packet;

namespace Mass.Game.Proxy.Packets.Play;

[PacketVersion(EnumProtocolVersion.V12111, 110)]
[Packet(EnumConnectionState.Play, EnumPacketDirection.Clientbound)]
[PacketVersion(EnumProtocolVersion.V1206, 99)]
public class ClientboundSetSubtitleTextPacket(EnumProtocolVersion version)
    : IPacket, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public NbtTag? TitleText { get; set; }

    public void Read(IByteBuffer buffer) => TitleText = buffer.ReadNbtTag(version);

    public void Write(IByteBuffer buffer) => buffer.WriteNbtTag(TitleText, version);

    public bool Handle(Connection connection)
        => false;
}
