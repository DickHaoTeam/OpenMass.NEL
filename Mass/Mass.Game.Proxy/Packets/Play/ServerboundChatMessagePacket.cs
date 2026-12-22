using DotNetty.Buffers;
using Mass.Application.Event;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Minecraft;
using Mass.Game.Proxy.Minecraft.Events.Play;
using Mass.Game.Proxy.Network;
using Mass.Game.Proxy.Network.Interface;
using Mass.Game.Proxy.Network.Packet;

namespace Mass.Game.Proxy.Packets.Play;

[PacketVersion(EnumProtocolVersion.V1710, 1)]
[PacketVersion(EnumProtocolVersion.V189, 1)]
[PacketVersion(EnumProtocolVersion.V1122, 2)]
[PacketVersion(EnumProtocolVersion.V1181, 3)]
[PacketVersion(EnumProtocolVersion.V1201, 5)]
[PacketVersion(EnumProtocolVersion.V1211, 6)]
[Packet(EnumConnectionState.Play, EnumPacketDirection.Serverbound)]
[PacketVersion(EnumProtocolVersion.V1206, 6)]
public class ServerboundChatMessagePacket(EnumProtocolVersion version)
    : IPacket, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public string Message { get; set; } = string.Empty;

    public long Timestamp { get; set; }

    public long Salt { get; set; }

    public Optional<byte[]> Signature { get; set; } = Optional<byte[]>.Empty();

    public int MessageCount { get; set; }

    public FixedBitSet Acknowledged { get; set; } = null!;

    public void Read(IByteBuffer buffer)
    {
        Message = buffer.ReadString();
        if (version >= EnumProtocolVersion.V1201)
        {
            Timestamp = buffer.ReadLong();
            Salt = buffer.ReadLong();
            Signature = buffer.ReadOptional(_ => buffer.ReadAsBytes(256));
            MessageCount = buffer.ReadVarInt();
            Acknowledged = buffer.ReadFixedBitSet(20);
        }
    }

    public void Write(IByteBuffer buffer)
    {
        buffer.WriteString(Message);
        if (version >= EnumProtocolVersion.V1201)
        {
            buffer.WriteLong(Timestamp);
            buffer.WriteLong(Salt);
            buffer.WriteOptional(Signature, signature => { buffer.WriteBytes(signature); });
            buffer.WriteVarInt(MessageCount);
            buffer.WriteFixedBitSet(Acknowledged);
        }
    }

    public bool Handle(Connection connection)
    {
        var eventClientChat = new EventClientChat(connection.Minecraft, Message);
        return EventBus.Instance.CallBack(eventClientChat);
    }
}
