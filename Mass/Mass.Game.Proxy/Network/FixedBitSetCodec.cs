using DotNetty.Buffers;

namespace Mass.Game.Proxy.Network;

public static class FixedBitSetCodec
{
    public static FixedBitSet ReadFixedBitSet(this IByteBuffer buffer, int bitLength)
        => new(buffer.ReadAsBytes(FixedBitSet.FixedBitSetLength(bitLength)), bitLength);

    public static IByteBuffer WriteFixedBitSet(this IByteBuffer buffer, FixedBitSet fixedBitSet)
        => buffer.WriteBytes(fixedBitSet.ToArray());
}
