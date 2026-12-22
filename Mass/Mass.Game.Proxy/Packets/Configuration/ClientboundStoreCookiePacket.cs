using System.Text.Json.Serialization;
using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Minecraft;
using Mass.Game.Proxy.Network;
using Mass.Game.Proxy.Network.Converters;
using Mass.Game.Proxy.Network.Interface;
using Mass.Game.Proxy.Network.Packet;

namespace Mass.Game.Proxy.Packets.Configuration;

[Packet(EnumConnectionState.Configuration, EnumPacketDirection.Clientbound)]
[PacketVersion(EnumProtocolVersion.V1211, 10)]
[PacketVersion(EnumProtocolVersion.V1206, 10)]
[PacketVersion(EnumProtocolVersion.V1218, 10)]
[PacketVersion(EnumProtocolVersion.V1219, 10)]
[PacketVersion(EnumProtocolVersion.V12111, 10)]
public class ClientboundStoreCookiePacket : IPacket, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public ClientboundStoreCookiePacket(EnumProtocolVersion version)
    {
    }

    public string Key { get; set; } = string.Empty;

    [JsonConverter(typeof(ByteBufferConverter))]
    public IByteBuffer Payload { get; set; } = Unpooled.Empty;

    public void Read(IByteBuffer buffer)
    {
        Key = buffer.ReadString();
        Payload = buffer.ReadAsBuffer();
    }

    public void Write(IByteBuffer buffer)
    {
        buffer.WriteString(Key);
        buffer.WriteBytes(Payload);
        Payload.Release();
    }

    public bool Handle(Connection connection)
        => false;
}
