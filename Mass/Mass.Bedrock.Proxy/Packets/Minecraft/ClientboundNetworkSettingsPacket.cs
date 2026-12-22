using DotNetty.Buffers;
using Mass.Bedrock.Proxy.Minecraft;
using Mass.Bedrock.Proxy.Network.Minecraft.Enums;
using Mass.Bedrock.Proxy.Network.Packet;

namespace Mass.Bedrock.Proxy.Packets.Minecraft;

[Packet(EnumPacketDirection.Clientbound, 143u)]
public class ClientboundNetworkSettingsPacket : PacketBase
{
    public ushort CompressionThreshold { get; set; }

    public ushort CompressionMethod { get; set; }

    public bool ClientThrottleEnabled { get; set; }

    public byte ClientThrottleThreshold { get; set; }

    public float ClientThrottleScalar { get; set; }

    public override void Read(IByteBuffer buffer)
    {
        CompressionThreshold = buffer.ReadUnsignedShortLE();
        CompressionMethod = buffer.ReadUnsignedShortLE();
        ClientThrottleEnabled = buffer.ReadBoolean();
        ClientThrottleThreshold = buffer.ReadByte();
        ClientThrottleScalar = buffer.ReadFloatLE();
    }

    public override void Write(IByteBuffer buffer)
    {
        buffer.WriteUnsignedShortLE(CompressionThreshold);
        buffer.WriteUnsignedShortLE(CompressionMethod);
        buffer.WriteBoolean(ClientThrottleEnabled);
        buffer.WriteByte(ClientThrottleThreshold);
        buffer.WriteFloatLE(ClientThrottleScalar);
    }

    public override bool Handle(Connection connection)
 => false;

    public override void After(Connection connection)
    {
        connection.EnableCompression(CompressionMethod);
    }
}
