using DotNetty.Buffers;
using Mass.Bedrock.Proxy.Network.Minecraft.Enums;
using Mass.Bedrock.Proxy.Network.Packet;

namespace Mass.Bedrock.Proxy.Packets.Minecraft;

[Packet(EnumPacketDirection.Clientbound, 2u)]
public class ClientboundPlayStatusPacket : PacketBase
{
    public EnumPlayStatus Status { get; set; }

    public override void Read(IByteBuffer buffer)
    {
        Status = (EnumPlayStatus)buffer.ReadInt();
    }

    public override void Write(IByteBuffer buffer)
    {
        buffer.WriteInt((int)Status);
    }
}
