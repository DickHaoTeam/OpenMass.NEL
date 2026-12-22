using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;

namespace Mass.Game.Proxy.Network.Component.Structured.Values;

public static class BlockPredicateCodec
{
    public static BlockPredicate ReadBlockPredicate(this IByteBuffer buffer, EnumProtocolVersion version)
    {
        var blockPredicate = new BlockPredicate(version);
        blockPredicate.Read(buffer);
        return blockPredicate;
    }

    public static IByteBuffer WriteBlockPredicate(this IByteBuffer buffer, BlockPredicate blockPredicate,
        EnumProtocolVersion version)
    {
        blockPredicate.Write(buffer);
        return buffer;
    }
}
