using DotNetty.Buffers;
using Mass.Application.Event;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Minecraft;
using Mass.Game.Proxy.Minecraft.Events.Play;
using Mass.Game.Proxy.Network;
using Mass.Game.Proxy.Network.Component.Chat;
using Mass.Game.Proxy.Network.Interface;
using Mass.Game.Proxy.Network.Nbt;
using Mass.Game.Proxy.Network.Packet;

namespace Mass.Game.Proxy.Packets.Play;

[PacketVersion(EnumProtocolVersion.V1211, 108)]
[PacketVersion(EnumProtocolVersion.V1206, 108)]
[PacketVersion(EnumProtocolVersion.V1201, 100)]
[Packet(EnumConnectionState.Play, EnumPacketDirection.Clientbound)]
[PacketVersion(EnumProtocolVersion.V12111, 119)]
public class ClientboundSystemChatMessagePacket(EnumProtocolVersion version)
    : IPacket, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public ClientboundSystemChatMessagePacket(EnumProtocolVersion version, TextComponent text)
        : this(version)
    {
        if (version >= EnumProtocolVersion.V1206)
            NbtContent = text.ToNbt();
        else
            Content = text.ToString();
    }

    public NbtTag? NbtContent { get; set; }

    public string? Content { get; set; }

    public bool Overlay { get; set; }

    public void Read(IByteBuffer buffer)
    {
        if (version < EnumProtocolVersion.V1206)
            Content = buffer.ReadString();
        else
            NbtContent = buffer.ReadNbtTag(version);
        Overlay = buffer.ReadBoolean();
    }

    public void Write(IByteBuffer buffer)
    {
        if (version >= EnumProtocolVersion.V1206)
            buffer.WriteNbtTag(NbtContent, version);
        else
            buffer.WriteString(Content ?? string.Empty);
        buffer.WriteBoolean(Overlay);
    }

    public bool Handle(Connection connection)
    {
        var textComponent = version >= EnumProtocolVersion.V1206
            ? TextComponent.FromNbt(NbtContent)
            : TextComponent.FromJson(Content ?? string.Empty);
        if (textComponent != null)
        {
            var eventServerChat = new EventServerChat(connection.Minecraft, textComponent);
            return EventBus.Instance.CallBack(eventServerChat);
        }

        return false;
    }
}
