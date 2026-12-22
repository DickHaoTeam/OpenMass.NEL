using DotNetty.Buffers;

namespace Mass.Game.Proxy.Network.Item;

public static class KnownPackCodec
{
    public static KnownPack ReadKnownPack(this IByteBuffer buffer)
    {
        KnownPack knownPack = new();
        knownPack.Read(buffer);
        return knownPack;
    }

    public static IByteBuffer WriteKnownPack(this IByteBuffer buffer, KnownPack knownPack)
    {
        knownPack.Write(buffer);
        return buffer;
    }
}
