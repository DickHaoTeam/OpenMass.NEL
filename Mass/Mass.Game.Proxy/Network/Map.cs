using System;
using System.Collections.Generic;
using DotNetty.Buffers;

namespace Mass.Game.Proxy.Network;

public static class Map
{
    public static Dictionary<TKey, TValue> ReadMap<TKey, TValue>(this IByteBuffer buffer,
        Func<IByteBuffer, TKey> keyReader, Func<IByteBuffer, TValue> valueReader) where TKey : notnull
    {
        Dictionary<TKey, TValue> dictionary = [];
        var num = buffer.ReadVarInt();
        for (var i = 0; i < num; i++)
        {
            var key = keyReader(buffer);
            var value = valueReader(buffer);
            dictionary[key] = value;
        }

        return dictionary;
    }

    public static IByteBuffer WriteMap<TKey, TValue>(this IByteBuffer buffer, Dictionary<TKey, TValue> dictionary,
        Action<TKey> keyWriter, Action<TValue> valueWriter) where TKey : notnull
    {
        buffer.WriteVarInt(dictionary.Count);
        foreach (var item in dictionary)
        {
            keyWriter(item.Key);
            valueWriter(item.Value);
        }

        return buffer;
    }
}
