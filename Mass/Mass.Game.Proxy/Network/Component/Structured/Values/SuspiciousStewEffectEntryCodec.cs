using DotNetty.Buffers;

namespace Mass.Game.Proxy.Network.Component.Structured.Values;

public static class SuspiciousStewEffectEntryCodec
{
    public static SuspiciousStewEffectEntry ReadSuspiciousStewEffectEntry(this IByteBuffer buffer)
    {
        SuspiciousStewEffectEntry suspiciousStewEffectEntry = new();
        suspiciousStewEffectEntry.Read(buffer);
        return suspiciousStewEffectEntry;
    }

    public static IByteBuffer WriteSuspiciousStewEffectEntry(this IByteBuffer buffer,
        SuspiciousStewEffectEntry suspiciousStewEffectEntry)
    {
        suspiciousStewEffectEntry.Write(buffer);
        return buffer;
    }
}
