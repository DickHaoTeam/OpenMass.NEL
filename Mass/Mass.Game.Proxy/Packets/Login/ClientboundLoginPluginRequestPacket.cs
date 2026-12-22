using System.Text.Json.Serialization;
using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Minecraft;
using Mass.Game.Proxy.Network;
using Mass.Game.Proxy.Network.Converters;
using Mass.Game.Proxy.Network.Interface;
using Mass.Game.Proxy.Network.Packet;

namespace Mass.Game.Proxy.Packets.Login;

[Packet(EnumConnectionState.Login, EnumPacketDirection.Clientbound)]
[PacketVersion(EnumProtocolVersion.V1219, 4)]
[PacketVersion(EnumProtocolVersion.V1218, 4)]
[PacketVersion(EnumProtocolVersion.V1211, 4)]
[PacketVersion(EnumProtocolVersion.V1201, 4)]
[PacketVersion(EnumProtocolVersion.V1181, 4)]
[PacketVersion(EnumProtocolVersion.V12111, 4)]
[PacketVersion(EnumProtocolVersion.V1206, 4)]
public class ClientboundLoginPluginRequestPacket : IPacket, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public ClientboundLoginPluginRequestPacket(EnumProtocolVersion version)
    {
    }

    public int MessageId { get; set; }

    public string Channel { get; set; } = string.Empty;

    [JsonConverter(typeof(ByteBufferConverter))]
    public IByteBuffer Data { get; set; } = Unpooled.Empty;

    public void Read(IByteBuffer buffer)
    {
        MessageId = buffer.ReadVarInt();
        Channel = buffer.ReadString();
        Data = buffer.ReadAsBuffer();
    }

    public void Write(IByteBuffer buffer)
    {
        buffer.WriteVarInt(MessageId);
        buffer.WriteString(Channel);
        buffer.WriteBytes(Data);
        Data.Release();
    }

    public bool Handle(Connection connection)
        => false;
}
