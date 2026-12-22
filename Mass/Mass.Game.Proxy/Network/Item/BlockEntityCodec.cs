using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;

namespace Mass.Game.Proxy.Network.Item;

public static class BlockEntityCodec
{
    public static BlockEntity ReadBlockEntity(this IByteBuffer buffer, EnumProtocolVersion version)
    {
        var blockEntity = new BlockEntity(version);
        blockEntity.Read(buffer);
        return blockEntity;
    }

    public static IByteBuffer WriteBlockEntity(this IByteBuffer buffer, BlockEntity blockEntity,
        EnumProtocolVersion version)
    {
        blockEntity.Write(buffer);
        return buffer;
    }
}
