using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Minecraft;
using Mass.Game.Proxy.Network;
using Mass.Game.Proxy.Network.Interface;
using Mass.Game.Proxy.Network.Packet;

namespace Mass.Game.Proxy.Packets.Status;

[PacketAllVersion(0)]
[Packet(EnumConnectionState.Status, EnumPacketDirection.Clientbound)]
public class ClientboundStatusResponsePacket : IPacket, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public ClientboundStatusResponsePacket(EnumProtocolVersion version)
    {
    }

    public ClientboundStatusResponsePacket(EnumProtocolVersion version, string json)
        : this(version)
    {
        Json = json;
    }

    public string Json { get; set; } = string.Empty;

    public void Read(IByteBuffer buffer) => Json = buffer.ReadString();

    public void Write(IByteBuffer buffer) => buffer.WriteString(Json);

    public bool Handle(Connection connection)
        => true;
}
