using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;

namespace Mass.Game.Proxy.Network.Component.Structured.Values;

public static class OccupantCodec
{
    public static Occupant ReadOccupant(this IByteBuffer buffer, EnumProtocolVersion version)
    {
        var occupant = new Occupant(version);
        occupant.Read(buffer);
        return occupant;
    }

    public static IByteBuffer WriteOccupant(this IByteBuffer buffer, Occupant occupant, EnumProtocolVersion version)
    {
        occupant.Write(buffer);
        return buffer;
    }
}
