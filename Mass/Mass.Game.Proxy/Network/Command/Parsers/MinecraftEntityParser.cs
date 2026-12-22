using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Network.Command.Enums;
using Mass.Game.Proxy.Network.Interface;
using Mass.Game.Proxy.Network.Packet;

namespace Mass.Game.Proxy.Network.Command.Parsers;

[PacketVersion(EnumProtocolVersion.V1201, 6)]
[PacketVersion(EnumProtocolVersion.V1206, 6)]
[PacketVersion(EnumProtocolVersion.V1211, 6)]
public class MinecraftEntityParser : IParser, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public EntityFlag Flag { get; set; }

    public void Read(IByteBuffer buffer) => Flag = (EntityFlag)buffer.ReadByte();

    public void Write(IByteBuffer buffer) => buffer.WriteByte((int)Flag);
}
