using DotNetty.Buffers;

namespace Mass.Game.Proxy.Network.Component.Structured.Values;

public static class FireworkExplosionCodec
{
    public static FireworkExplosion ReadFireworkExplosion(this IByteBuffer buffer)
    {
        FireworkExplosion fireworkExplosion = new();
        fireworkExplosion.Read(buffer);
        return fireworkExplosion;
    }

    public static IByteBuffer WriteFireworkExplosion(this IByteBuffer buffer, FireworkExplosion fireworkExplosion)
    {
        fireworkExplosion.Write(buffer);
        return buffer;
    }
}
