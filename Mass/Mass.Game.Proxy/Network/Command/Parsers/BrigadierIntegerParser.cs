using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Network.Command.Enums;
using Mass.Game.Proxy.Network.Interface;
using Mass.Game.Proxy.Network.Packet;

namespace Mass.Game.Proxy.Network.Command.Parsers;

[PacketVersion(EnumProtocolVersion.V1211, 3)]
[PacketVersion(EnumProtocolVersion.V1206, 3)]
[PacketVersion(EnumProtocolVersion.V1201, 3)]
public class BrigadierIntegerParser : IParser, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public MinMaxFlags Flags { get; set; }

    public int Min { get; set; }

    public int Max { get; set; }

    public void Read(IByteBuffer buffer)
    {
        Flags = (MinMaxFlags)buffer.ReadByte();
        if (Flags.HasFlag(MinMaxFlags.Min)) Min = buffer.ReadInt();
        if (Flags.HasFlag(MinMaxFlags.Max)) Max = buffer.ReadInt();
    }

    public void Write(IByteBuffer buffer)
    {
        buffer.WriteByte((int)Flags);
        if (Flags.HasFlag(MinMaxFlags.Min)) buffer.WriteInt(Min);
        if (Flags.HasFlag(MinMaxFlags.Max)) buffer.WriteInt(Max);
    }
}
