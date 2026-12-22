using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Network.Command.Enums;
using Mass.Game.Proxy.Network.Interface;
using Mass.Game.Proxy.Network.Packet;

namespace Mass.Game.Proxy.Network.Command.Parsers;

[PacketVersion(EnumProtocolVersion.V1201, 2)]
[PacketVersion(EnumProtocolVersion.V1206, 2)]
[PacketVersion(EnumProtocolVersion.V1211, 2)]
public class BrigadierDoubleParser : IParser, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public MinMaxFlags Flags { get; set; }

    public double Min { get; set; }

    public double Max { get; set; }

    public void Read(IByteBuffer buffer)
    {
        Flags = (MinMaxFlags)buffer.ReadByte();
        if (Flags.HasFlag(MinMaxFlags.Min)) Min = buffer.ReadDouble();
        if (Flags.HasFlag(MinMaxFlags.Max)) Max = buffer.ReadDouble();
    }

    public void Write(IByteBuffer buffer)
    {
        buffer.WriteByte((int)Flags);
        if (Flags.HasFlag(MinMaxFlags.Min)) buffer.WriteDouble(Min);
        if (Flags.HasFlag(MinMaxFlags.Max)) buffer.WriteDouble(Max);
    }
}
