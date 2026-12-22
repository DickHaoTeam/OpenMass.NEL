using System;
using DotNetty.Buffers;

namespace Mass.Game.Proxy.Network;

public static class OptionalCodec
{
    public static Optional<T> ReadOptional<T>(this IByteBuffer buffer, Func<IByteBuffer, T> reader)
    {
        if (!buffer.ReadBoolean()) return Optional<T>.Empty();
        return Optional<T>.Of(reader(buffer));
    }

    public static IByteBuffer WriteOptional<T>(this IByteBuffer buffer, Optional<T> optional, Action<T> writer)
    {
        buffer.WriteBoolean(optional?.HasValue ?? false);
        if (optional != null && optional.HasValue) writer(optional.Value);
        return buffer;
    }
}
