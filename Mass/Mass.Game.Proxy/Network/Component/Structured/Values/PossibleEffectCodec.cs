using DotNetty.Buffers;

namespace Mass.Game.Proxy.Network.Component.Structured.Values;

public static class PossibleEffectCodec
{
    public static PossibleEffect ReadPossibleEffect(this IByteBuffer buffer)
    {
        PossibleEffect possibleEffect = new();
        possibleEffect.Read(buffer);
        return possibleEffect;
    }

    public static IByteBuffer WritePossibleEffect(this IByteBuffer buffer, PossibleEffect possibleEffect)
    {
        possibleEffect.Write(buffer);
        return buffer;
    }
}
