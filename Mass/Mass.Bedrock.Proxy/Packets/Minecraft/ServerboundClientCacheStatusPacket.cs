using DotNetty.Buffers;
using Mass.Bedrock.Proxy.Minecraft;
using Mass.Bedrock.Proxy.Network.Minecraft.Enums;
using Mass.Bedrock.Proxy.Network.Packet;

namespace Mass.Bedrock.Proxy.Packets.Minecraft;

[Packet(EnumPacketDirection.Serverbound, 129u)]
public class ServerboundClientCacheStatusPacket : PacketBase
{
    public bool Enabled { get; set; }

    public override void Read(IByteBuffer buffer)
    {
        Enabled = buffer.ReadBoolean();
    }

    public override void Write(IByteBuffer buffer)
    {
        buffer.WriteBoolean(Enabled);
    }

    public override bool Handle(Connection connection)
 => false;
}
