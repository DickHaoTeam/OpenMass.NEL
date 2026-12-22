using System.Text.Json.Serialization;
using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Minecraft;
using Mass.Game.Proxy.Network;
using Mass.Game.Proxy.Network.Converters;
using Mass.Game.Proxy.Network.Interface;
using Mass.Game.Proxy.Network.Packet;

namespace Mass.Game.Proxy.Packets.Common;

public class PluginMessagePacket(EnumProtocolVersion version)
    : IPacket, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public string Channel { get; set; } = string.Empty;

    [JsonConverter(typeof(ByteBufferConverter))]
    public IByteBuffer Data { get; set; } = Unpooled.Empty;

    public void Read(IByteBuffer buffer)
    {
        Channel = buffer.ReadString();
        if (version <= EnumProtocolVersion.V1710) buffer.ReadShort();
        Data = buffer.ReadAsBuffer();
    }

    public void Write(IByteBuffer buffer)
    {
        buffer.WriteString(Channel);
        if (version <= EnumProtocolVersion.V1710) buffer.WriteShort(Data.ReadableBytes);
        buffer.WriteBytes(Data);
        Data.Release();
    }

    public virtual bool Handle(Connection connection)
        => false;
}
