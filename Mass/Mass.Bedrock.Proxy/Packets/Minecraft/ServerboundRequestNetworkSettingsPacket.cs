using DotNetty.Buffers;
using Mass.Bedrock.Proxy.Minecraft;
using Mass.Bedrock.Proxy.Network.Minecraft.Enums;
using Mass.Bedrock.Proxy.Network.Packet;

namespace Mass.Bedrock.Proxy.Packets.Minecraft;

[Packet(EnumPacketDirection.Serverbound, 193u)]
public class ServerboundRequestNetworkSettingsPacket : PacketBase
{
    public EnumProtocolVersion ProtocolVersion { get; set; }

    public override void Read(IByteBuffer buffer)
    {
        ProtocolVersion = (EnumProtocolVersion)buffer.ReadInt();
    }

    public override void Write(IByteBuffer buffer)
    {
        buffer.WriteInt((int)ProtocolVersion);
    }

    public override bool Handle(Connection connection)
    {
        connection.ProtocolVersion = ProtocolVersion;
        return false;
    }
}
