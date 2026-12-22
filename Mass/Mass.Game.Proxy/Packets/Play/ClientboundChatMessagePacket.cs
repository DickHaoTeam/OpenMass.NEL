using System;
using DotNetty.Buffers;
using Mass.Application.Event;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Minecraft;
using Mass.Game.Proxy.Minecraft.Events.Play;
using Mass.Game.Proxy.Network;
using Mass.Game.Proxy.Network.Component.Chat;
using Mass.Game.Proxy.Network.Interface;
using Mass.Game.Proxy.Network.Packet;

namespace Mass.Game.Proxy.Packets.Play;

[PacketVersion(EnumProtocolVersion.V1181, 15)]
[PacketVersion(EnumProtocolVersion.V1710, 2)]
[Packet(EnumConnectionState.Play, EnumPacketDirection.Clientbound)]
[PacketVersion(EnumProtocolVersion.V189, 2)]
[PacketVersion(EnumProtocolVersion.V1122, 15)]
public class ClientboundChatMessagePacket(EnumProtocolVersion version)
    : IPacket, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public ClientboundChatMessagePacket(EnumProtocolVersion version, TextComponent text)
        : this(version)
    {
        JsonData = text.ToString();
    }

    public string JsonData { get; set; } = string.Empty;

    public EnumChatMessagePosition Position { get; set; } = EnumChatMessagePosition.SystemMessage;

    public Guid Sender { get; set; } = Guid.Empty;

    public void Read(IByteBuffer buffer)
    {
        JsonData = buffer.ReadString();
        if (version > EnumProtocolVersion.V1710) Position = (EnumChatMessagePosition)buffer.ReadByte();
        if (version >= EnumProtocolVersion.V1181) Sender = buffer.ReadUuid(version);
    }

    public void Write(IByteBuffer buffer)
    {
        buffer.WriteString(JsonData);
        if (version > EnumProtocolVersion.V1710) buffer.WriteByte((byte)Position);
        if (version >= EnumProtocolVersion.V1181) buffer.WriteUuid(Sender, version);
    }

    public bool Handle(Connection connection)
    {
        var textComponent = TextComponent.FromJson(JsonData);
        if (textComponent == null) return false;
        var eventServerChat = new EventServerChat(connection.Minecraft, textComponent);
        return EventBus.Instance.CallBack(eventServerChat);
    }
}
