using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Network.Command.Enums;
using Mass.Game.Proxy.Network.Interface;
using Mass.Game.Proxy.Network.Packet;

namespace Mass.Game.Proxy.Network.Command.Parsers;

[PacketVersion(EnumProtocolVersion.V1201, 5)]
[PacketVersion(EnumProtocolVersion.V1206, 5)]
[PacketVersion(EnumProtocolVersion.V1211, 5)]
public class BrigadierStringParser : IParser, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public StringBehavior Behavior { get; set; }

    public void Read(IByteBuffer buffer) => Behavior = (StringBehavior)buffer.ReadVarInt();

    public void Write(IByteBuffer buffer) => buffer.WriteVarInt((int)Behavior);
}
