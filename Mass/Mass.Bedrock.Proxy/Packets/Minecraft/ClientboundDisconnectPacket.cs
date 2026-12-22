using DotNetty.Buffers;
using Mass.Bedrock.Proxy.Network;
using Mass.Bedrock.Proxy.Network.Minecraft.Enums;
using Mass.Bedrock.Proxy.Network.Packet;

namespace Mass.Bedrock.Proxy.Packets.Minecraft;

[Packet(EnumPacketDirection.Clientbound, 5u)]
public class ClientboundDisconnectPacket : PacketBase
{
    public int Reason { get; set; }

    public bool SkipMessage { get; set; }

    public string Message { get; set; } = string.Empty;

    public string FilteredMessage { get; set; } = string.Empty;

    public override void Read(IByteBuffer buffer)
    {
        Reason = buffer.ReadVarInt32();
        SkipMessage = buffer.ReadBoolean();
        if (!SkipMessage)
        {
            Message = buffer.ReadString();
            FilteredMessage = buffer.ReadString();
        }
    }

    public override void Write(IByteBuffer buffer)
    {
        buffer.WriteVarInt32(Reason);
        buffer.WriteBoolean(SkipMessage);
        if (!SkipMessage)
        {
            buffer.WriteString(Message);
            buffer.WriteString(FilteredMessage);
        }
    }
}
