using DotNetty.Buffers;

namespace Mass.Game.Proxy.Network.Component.Structured.Values;

public static class RuleCodec
{
    public static Rule ReadRule(this IByteBuffer buffer)
    {
        Rule rule = new();
        rule.Read(buffer);
        return rule;
    }

    public static IByteBuffer WriteRule(this IByteBuffer buffer, Rule rule)
    {
        rule.Write(buffer);
        return buffer;
    }
}
