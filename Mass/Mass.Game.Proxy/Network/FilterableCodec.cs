using System;
using DotNetty.Buffers;

namespace Mass.Game.Proxy.Network;

public static class FilterableCodec
{
    public static Filterable<T> ReadFilterable<T>(this IByteBuffer buffer, Func<IByteBuffer, T> reader)
    {
        var value = reader(buffer);
        var optional = buffer.ReadOptional(reader);
        return new Filterable<T>(value, optional);
    }

    public static IByteBuffer WriteFilterable<T>(this IByteBuffer buffer, Filterable<T> filterable, Action<T> writer)
    {
        writer(filterable.Value);
        buffer.WriteOptional(filterable.Optional, writer);
        return buffer;
    }
}
