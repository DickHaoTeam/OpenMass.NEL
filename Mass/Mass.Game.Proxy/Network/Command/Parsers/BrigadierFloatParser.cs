using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Network.Command.Enums;
using Mass.Game.Proxy.Network.Interface;
using Mass.Game.Proxy.Network.Packet;

namespace Mass.Game.Proxy.Network.Command.Parsers;

[PacketVersion(EnumProtocolVersion.V1211, 1)]
[PacketVersion(EnumProtocolVersion.V1206, 1)]
[PacketVersion(EnumProtocolVersion.V1201, 1)]
public class BrigadierFloatParser : IParser, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public MinMaxFlags Flags { get; set; }

    public float Min { get; set; }

    public float Max { get; set; }

    public void Read(IByteBuffer buffer)
    {
        Flags = (MinMaxFlags)buffer.ReadByte();
        if (Flags.HasFlag(MinMaxFlags.Min)) Min = buffer.ReadFloat();
        if (Flags.HasFlag(MinMaxFlags.Max)) Max = buffer.ReadFloat();
    }

    public void Write(IByteBuffer buffer)
    {
        buffer.WriteByte((int)Flags);
        if (Flags.HasFlag(MinMaxFlags.Min)) buffer.WriteFloat(Min);
        if (Flags.HasFlag(MinMaxFlags.Max)) buffer.WriteFloat(Max);
    }
}
