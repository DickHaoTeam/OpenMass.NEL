using DotNetty.Buffers;

namespace Mass.Game.Proxy.Network;

public static class PositionCodec
{
    public static Position ReadPosition(this IByteBuffer buffer)
        => new(buffer.ReadLong());

    public static IByteBuffer WritePosition(this IByteBuffer buffer, Position position)
    {
        buffer.WriteLong(position.Encoded);
        return buffer;
    }
}
