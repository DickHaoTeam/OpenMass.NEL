using System.Text.Json.Serialization;
using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Minecraft;
using Mass.Game.Proxy.Network;
using Mass.Game.Proxy.Network.Converters;
using Mass.Game.Proxy.Network.Interface;
using Mass.Game.Proxy.Network.Packet;

namespace Mass.Game.Proxy.Packets.Login;

[PacketVersion(EnumProtocolVersion.V1219, 2)]
[PacketVersion(EnumProtocolVersion.V1218, 2)]
[PacketVersion(EnumProtocolVersion.V1211, 2)]
[PacketVersion(EnumProtocolVersion.V1206, 2)]
[PacketVersion(EnumProtocolVersion.V12111, 2)]
[PacketVersion(EnumProtocolVersion.V1201, 2)]
[PacketVersion(EnumProtocolVersion.V1181, 2)]
[Packet(EnumConnectionState.Login, EnumPacketDirection.Serverbound)]
public class ServerboundLoginPluginResponsePacket : IPacket, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public ServerboundLoginPluginResponsePacket(EnumProtocolVersion version)
    {
    }

    public int MessageId { get; set; }

    public bool Successful { get; set; }

    [JsonConverter(typeof(ByteBufferConverter))]
    public IByteBuffer Data { get; set; } = Unpooled.Empty;

    public void Read(IByteBuffer buffer)
    {
        MessageId = buffer.ReadVarInt();
        Successful = buffer.ReadBoolean();
        Data = buffer.ReadAsBuffer();
    }

    public void Write(IByteBuffer buffer)
    {
        buffer.WriteVarInt(MessageId);
        buffer.WriteBoolean(Successful);
        buffer.WriteBytes(Data);
        Data.Release();
    }

    public bool Handle(Connection connection)
        => false;
}
