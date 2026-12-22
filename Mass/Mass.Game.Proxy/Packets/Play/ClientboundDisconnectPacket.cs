using DotNetty.Buffers;
using Mass.Application.Event;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Minecraft;
using Mass.Game.Proxy.Minecraft.Events;
using Mass.Game.Proxy.Network;
using Mass.Game.Proxy.Network.Component.Chat;
using Mass.Game.Proxy.Network.Interface;
using Mass.Game.Proxy.Network.Nbt;
using Mass.Game.Proxy.Network.Packet;

namespace Mass.Game.Proxy.Packets.Play;

[PacketVersion(EnumProtocolVersion.V1206, 29)]
[PacketVersion(EnumProtocolVersion.V189, 64)]
[PacketVersion(EnumProtocolVersion.V1211, 29)]
[PacketVersion(EnumProtocolVersion.V1710, 64)]
[PacketVersion(EnumProtocolVersion.V1201, 26)]
[PacketVersion(EnumProtocolVersion.V1181, 26)]
[Packet(EnumConnectionState.Play, EnumPacketDirection.Clientbound)]
[PacketVersion(EnumProtocolVersion.V12111, 32)]
[PacketVersion(EnumProtocolVersion.V1122, 26)]
public class ClientboundDisconnectPacket(EnumProtocolVersion version)
    : IPacket, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public ClientboundDisconnectPacket(EnumProtocolVersion version, TextComponent text)
        : this(version)
    {
        if (version >= EnumProtocolVersion.V1206)
            NbtReason = text.ToNbt();
        else
            Reason = text.ToString();
    }

    public NbtTag? NbtReason { get; set; }

    public string? Reason { get; set; }

    public void Read(IByteBuffer buffer)
    {
        if (version >= EnumProtocolVersion.V1206)
            NbtReason = buffer.ReadNbtTag(version);
        else
            Reason = buffer.ReadString();
    }

    public void Write(IByteBuffer buffer)
    {
        if (version < EnumProtocolVersion.V1206)
            buffer.WriteString(Reason ?? string.Empty);
        else
            buffer.WriteNbtTag(NbtReason, version);
    }

    public bool Handle(Connection connection)
    {
        var eventDisconnect = new EventDisconnect(connection.Minecraft, EnumConnectionState.Play,
            version >= EnumProtocolVersion.V1206 ? TextComponent.FromNbt(NbtReason) : TextComponent.FromJson(Reason ?? string.Empty));
        EventBus.Instance.CallBack(eventDisconnect);
        return false;
    }
}
