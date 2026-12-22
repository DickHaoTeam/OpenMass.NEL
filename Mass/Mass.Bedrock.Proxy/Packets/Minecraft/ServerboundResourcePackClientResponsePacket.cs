using System.Collections.Generic;
using DotNetty.Buffers;
using Mass.Bedrock.Proxy.Network;
using Mass.Bedrock.Proxy.Network.Minecraft.Enums;
using Mass.Bedrock.Proxy.Network.Packet;

namespace Mass.Bedrock.Proxy.Packets.Minecraft;

[Packet(EnumPacketDirection.Serverbound, 8u)]
public class ServerboundResourcePackClientResponsePacket : PacketBase
{
    public EnumResponseStatus Status { get; set; }

    public List<string> PackIds { get; set; } = [];

    public override void Read(IByteBuffer buffer)
    {
        Status = (EnumResponseStatus)buffer.ReadByte();
        var num = buffer.ReadUnsignedShortLE();
        for (var i = 0; i < num; i++)
        {
            PackIds.Add(buffer.ReadString());
        }
    }

    public override void Write(IByteBuffer buffer)
    {
        buffer.WriteByte((int)Status);
        buffer.WriteUnsignedShortLE((ushort)PackIds.Count);
        foreach (var packId in PackIds)
        {
            buffer.WriteString(packId);
        }
    }
}
