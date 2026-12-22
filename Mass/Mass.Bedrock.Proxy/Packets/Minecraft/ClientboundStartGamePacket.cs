using System;
using DotNetty.Buffers;
using Mass.Bedrock.Proxy.Minecraft;
using Mass.Bedrock.Proxy.Network;
using Mass.Bedrock.Proxy.Network.Minecraft.Enums;
using Mass.Bedrock.Proxy.Network.Packet;

namespace Mass.Bedrock.Proxy.Packets.Minecraft;

[Packet(EnumPacketDirection.Clientbound, 11u)]
public class ClientboundStartGamePacket : PacketBase
{
    public long EntityRuntimeId { get; set; }

    public byte[] ExtraData { get; set; } = [];

    public override void Read(IByteBuffer buffer)
    {
        EntityRuntimeId = buffer.ReadVarInt64();
        ExtraData = buffer.ReadAsBytes(buffer.ReadableBytes);
    }

    public override void Write(IByteBuffer buffer)
    {
        buffer.WriteVarInt64(EntityRuntimeId);
        buffer.WriteBytes(ExtraData);
    }

    public override bool Handle(Connection connection)
    {
        connection.LocalPlayerId = EntityRuntimeId;
        return false;
    }
}
