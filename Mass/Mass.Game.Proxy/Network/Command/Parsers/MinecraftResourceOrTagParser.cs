using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Network.Interface;
using Mass.Game.Proxy.Network.Packet;

namespace Mass.Game.Proxy.Network.Command.Parsers;

[PacketVersion(EnumProtocolVersion.V1201, 41)]
[PacketVersion(EnumProtocolVersion.V1211, 43)]
[PacketVersion(EnumProtocolVersion.V1206, 43)]
public class MinecraftResourceOrTagParser : IParser, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public string Registry { get; set; } = string.Empty;

    public void Read(IByteBuffer buffer) => Registry = buffer.ReadString();

    public void Write(IByteBuffer buffer) => buffer.WriteString(Registry);
}
