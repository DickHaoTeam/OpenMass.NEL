using System.Collections.Generic;
using DotNetty.Buffers;
using Mass.Application.Event;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Minecraft;
using Mass.Game.Proxy.Minecraft.Events.Play;
using Mass.Game.Proxy.Network;
using Mass.Game.Proxy.Network.Interface;
using Mass.Game.Proxy.Network.Item;
using Mass.Game.Proxy.Network.Packet;

namespace Mass.Game.Proxy.Packets.Play;

[Packet(EnumConnectionState.Play, EnumPacketDirection.Serverbound)]
[PacketVersion(EnumProtocolVersion.V1206, 5)]
[PacketVersion(EnumProtocolVersion.V1211, 5)]
[PacketVersion(EnumProtocolVersion.V1201, 4)]
public class ServerboundSignedChatCommandPacket : IPacket, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public ServerboundSignedChatCommandPacket(EnumProtocolVersion version)
    {
    }

    public string Command { get; set; } = string.Empty;

    public long Timestamp { get; set; }

    public long Salt { get; set; }

    public List<Signature> Signatures { get; set; } = [];

    public int MessageCount { get; set; }

    public FixedBitSet Acknowledged { get; set; } = null!;

    public void Read(IByteBuffer buffer)
    {
        Command = buffer.ReadString();
        Timestamp = buffer.ReadLong();
        Salt = buffer.ReadLong();
        Signatures = buffer.ReadPrefixedArray(_ => buffer.ReadSignature());
        MessageCount = buffer.ReadVarInt();
        Acknowledged = buffer.ReadFixedBitSet(20);
    }

    public void Write(IByteBuffer buffer)
    {
        buffer.WriteString(Command);
        buffer.WriteLong(Timestamp);
        buffer.WriteLong(Salt);
        buffer.WritePrefixedArray(Signatures, signature => { buffer.WriteSignature(signature); });
        buffer.WriteVarInt(MessageCount);
        buffer.WriteFixedBitSet(Acknowledged);
    }

    public bool Handle(Connection connection)
    {
        var eventClientChat = new EventClientChat(connection.Minecraft, "/" + Command);
        return EventBus.Instance.CallBack(eventClientChat);
    }
}
