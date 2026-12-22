using DotNetty.Buffers;

namespace Mass.Game.Proxy.Network.Component.Structured.Values;

public static class PotionEffectCodec
{
    public static PotionEffect ReadPotionEffect(this IByteBuffer buffer)
    {
        PotionEffect potionEffect = new();
        potionEffect.Read(buffer);
        return potionEffect;
    }

    public static IByteBuffer WritePotionEffect(this IByteBuffer buffer, PotionEffect potionEffect)
    {
        potionEffect.Write(buffer);
        return buffer;
    }
}
