using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Network.Command.Enums;
using Mass.Game.Proxy.Network.Interface;
using Mass.Game.Proxy.Network.Packet;

namespace Mass.Game.Proxy.Network.Command.Parsers;

[PacketVersion(EnumProtocolVersion.V1211, 30)]
[PacketVersion(EnumProtocolVersion.V1201, 29)]
[PacketVersion(EnumProtocolVersion.V1206, 30)]
public class MinecraftScoreHolderParser : IParser, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public ScoreFlag Flag { get; set; }

    public void Read(IByteBuffer buffer) => Flag = (ScoreFlag)buffer.ReadByte();

    public void Write(IByteBuffer buffer) => buffer.WriteByte((int)Flag);
}
