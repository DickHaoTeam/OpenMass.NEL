using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Network.Interface;
using Mass.Game.Proxy.Network.Packet;

namespace Mass.Game.Proxy.Network.Command.Parsers;

[PacketVersion(EnumProtocolVersion.V1211, 42)]
[PacketVersion(EnumProtocolVersion.V1206, 42)]
[PacketVersion(EnumProtocolVersion.V1201, 40)]
public class MinecraftTimeParser : IParser, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public int Min { get; set; }

    public void Read(IByteBuffer buffer) => Min = buffer.ReadInt();

    public void Write(IByteBuffer buffer) => buffer.WriteInt(Min);
}
