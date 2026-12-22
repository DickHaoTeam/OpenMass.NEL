using DotNetty.Buffers;

namespace Mass.Game.Proxy.Network.Item;

public static class GlobalPosCodec
{
    public static GlobalPos ReadGlobalPos(this IByteBuffer buffer)
    {
        GlobalPos globalPos = new();
        globalPos.Read(buffer);
        return globalPos;
    }

    public static IByteBuffer WriteGlobalPos(this IByteBuffer buffer, GlobalPos globalPos)
    {
        globalPos.Write(buffer);
        return buffer;
    }
}
