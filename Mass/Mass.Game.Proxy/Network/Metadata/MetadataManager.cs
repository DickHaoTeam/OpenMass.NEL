using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using DotNetty.Buffers;
using Mass.Common.Helpers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Network.Metadata.Values;

namespace Mass.Game.Proxy.Network.Metadata;

public static class MetadataManager
{
    private static readonly ConcurrentDictionary<EnumProtocolVersion, BiDictionary<int, Type>> MetadataTypes;

    static MetadataManager()
    {
        MetadataTypes = new ConcurrentDictionary<EnumProtocolVersion, BiDictionary<int, Type>>();
        foreach (var item in (from t in typeof(MetadataManager).Assembly.GetTypes()
                              where typeof(IMetadata).IsAssignableFrom(t) && !t.IsInterface && !t.IsAbstract
                              select t).ToList())
            foreach (var customAttribute in item.GetCustomAttributes<MetadataAttribute>())
                RegisterMetadata(customAttribute.Version, customAttribute.Id, item);
    }

    private static void RegisterMetadata(EnumProtocolVersion version, int id, Type type)
    {
        if (!MetadataTypes.TryGetValue(version, out var value)) value = [];
        value[id] = type;
        MetadataTypes[version] = value;
    }

    private static IMetadata GetMetadata(EnumProtocolVersion version, int id)
    {
        if ((!MetadataTypes.TryGetValue(version, out var value) &&
             !MetadataTypes.TryGetValue(EnumProtocolVersion.All, out value)) ||
            !value.TryGetValue(id, out var value2))
            throw new NotSupportedException($"Metadata type {id} is not supported");
        return (IMetadata)Activator.CreateInstance(value2, version)!;
    }

    private static int GetId(EnumProtocolVersion version, Type type)
    {
        if ((!MetadataTypes.TryGetValue(version, out var value) &&
             !MetadataTypes.TryGetValue(EnumProtocolVersion.All, out value)) ||
            !value.TryGetKey(type, out var key))
            throw new NotSupportedException("Metadata " + type.Name + " is not supported");
        return key;
    }

    public static List<MetadataEntry> ReadEntityMetadata(this IByteBuffer buffer, EnumProtocolVersion version)
    {
        List<MetadataEntry> list = [];
        while (true)
        {
            var b = buffer.ReadByte();
            if (b == byte.MaxValue) break;
            var id = buffer.ReadVarInt();
            var metadata = GetMetadata(version, id);
            metadata.Read(buffer);
            list.Add(new MetadataEntry(b, metadata));
        }

        return list;
    }

    public static void WriteEntityMetadata(this IByteBuffer buffer, List<MetadataEntry> entries,
        EnumProtocolVersion version)
    {
        foreach (var entry in entries)
        {
            buffer.WriteByte(entry.Index);
            buffer.WriteVarInt(GetId(version, entry.Value.GetType()));
            entry.Value.Write(buffer);
        }

        buffer.WriteByte(255);
    }
}
