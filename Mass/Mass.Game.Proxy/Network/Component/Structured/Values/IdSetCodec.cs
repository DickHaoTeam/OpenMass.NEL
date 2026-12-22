using DotNetty.Buffers;

namespace Mass.Game.Proxy.Network.Component.Structured.Values;

public static class IdSetCodec
{
    public static IdSet ReadIdSet(this IByteBuffer buffer)
    {
        IdSet idSet = new();
        idSet.Read(buffer);
        return idSet;
    }

    public static IByteBuffer WriteIdSet(this IByteBuffer buffer, IdSet idSet)
    {
        idSet.Write(buffer);
        return buffer;
    }
}
