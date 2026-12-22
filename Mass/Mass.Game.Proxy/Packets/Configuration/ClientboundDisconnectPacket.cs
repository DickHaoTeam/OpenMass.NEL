using DotNetty.Buffers;
using Mass.Application.Event;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Minecraft;
using Mass.Game.Proxy.Minecraft.Events;
using Mass.Game.Proxy.Network.Component.Chat;
using Mass.Game.Proxy.Network.Interface;
using Mass.Game.Proxy.Network.Nbt;
using Mass.Game.Proxy.Network.Packet;

namespace Mass.Game.Proxy.Packets.Configuration;

[Packet(EnumConnectionState.Configuration, EnumPacketDirection.Clientbound)]
[PacketVersion(EnumProtocolVersion.V1219, 2)]
[PacketVersion(EnumProtocolVersion.V1218, 2)]
[PacketVersion(EnumProtocolVersion.V1211, 2)]
[PacketVersion(EnumProtocolVersion.V1206, 2)]
[PacketVersion(EnumProtocolVersion.V12111, 2)]
public class ClientboundDisconnectPacket(EnumProtocolVersion version)
    : IPacket, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public ClientboundDisconnectPacket(EnumProtocolVersion version, TextComponent text)
        : this(version)
    {
        Reason = text.ToNbt();
    }

    public NbtTag? Reason { get; set; }

    public void Read(IByteBuffer buffer) => Reason = buffer.ReadNbtTag(version);

    public void Write(IByteBuffer buffer) => buffer.WriteNbtTag(Reason, version);

    public bool Handle(Connection connection)
    {
        var eventDisconnect = new EventDisconnect(connection.Minecraft, EnumConnectionState.Configuration,
            TextComponent.FromNbt(Reason));
        EventBus.Instance.CallBack(eventDisconnect);
        return false;
    }
}
