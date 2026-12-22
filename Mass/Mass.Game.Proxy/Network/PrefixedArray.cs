using System;
using System.Collections.Generic;
using DotNetty.Buffers;

namespace Mass.Game.Proxy.Network;

public static class PrefixedArray
{
    public static List<T> ReadPrefixedArray<T>(this IByteBuffer buffer, Func<IByteBuffer, T> reader)
    {
        List<T> list = [];
        var num = buffer.ReadVarInt();
        for (var i = 0; i < num; i++) list.Add(reader(buffer));
        return list;
    }

    public static IByteBuffer WritePrefixedArray<T>(this IByteBuffer buffer, List<T> list, Action<T> writer)
    {
        buffer.WriteVarInt(list.Count);
        foreach (var item in list) writer(item);
        return buffer;
    }
}
