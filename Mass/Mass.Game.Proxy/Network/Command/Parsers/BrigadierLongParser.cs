using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Network.Command.Enums;
using Mass.Game.Proxy.Network.Interface;
using Mass.Game.Proxy.Network.Packet;

namespace Mass.Game.Proxy.Network.Command.Parsers;

[PacketVersion(EnumProtocolVersion.V1201, 4)]
[PacketVersion(EnumProtocolVersion.V1211, 4)]
[PacketVersion(EnumProtocolVersion.V1206, 4)]
public class BrigadierLongParser : IParser, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public MinMaxFlags Flags { get; set; }

    public long Min { get; set; }

    public long Max { get; set; }

    public void Read(IByteBuffer buffer)
    {
        Flags = (MinMaxFlags)buffer.ReadByte();
        if (Flags.HasFlag(MinMaxFlags.Min)) Min = buffer.ReadLong();
        if (Flags.HasFlag(MinMaxFlags.Max)) Max = buffer.ReadLong();
    }

    public void Write(IByteBuffer buffer)
    {
        buffer.WriteByte((int)Flags);
        if (Flags.HasFlag(MinMaxFlags.Min)) buffer.WriteLong(Min);
        if (Flags.HasFlag(MinMaxFlags.Max)) buffer.WriteLong(Max);
    }
}
