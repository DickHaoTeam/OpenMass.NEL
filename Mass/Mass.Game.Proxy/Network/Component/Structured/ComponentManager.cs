using System;
using System.Collections.Concurrent;
using System.Linq;
using System.Reflection;
using DotNetty.Buffers;
using Mass.Common.Helpers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Network.Interface;

namespace Mass.Game.Proxy.Network.Component.Structured;

public static class ComponentManager
{
    private static readonly ConcurrentDictionary<EnumProtocolVersion, BiDictionary<int, Type>> Components;

    static ComponentManager()
    {
        Components = new ConcurrentDictionary<EnumProtocolVersion, BiDictionary<int, Type>>();
        foreach (var item in (from t in typeof(ComponentManager).Assembly.GetTypes()
                              where typeof(IComponent).IsAssignableFrom(t) && !t.IsInterface && !t.IsAbstract
                              select t).ToList())
        {
            var customAttribute = item.GetCustomAttribute<ComponentAttribute>();
            if (customAttribute != null) RegisterComponent(customAttribute.Version, customAttribute.Id, item);
        }
    }

    private static void RegisterComponent(EnumProtocolVersion version, int id, Type type)
    {
        if (!Components.TryGetValue(version, out var value)) value = [];
        value[id] = type;
        Components[version] = value;
    }

    private static IComponent GetComponent(EnumProtocolVersion version, int id)
    {
        if ((!Components.TryGetValue(EnumProtocolVersion.All, out var value) &&
             !Components.TryGetValue(version, out value)) ||
            !value.TryGetValue(id, out var value2))
            throw new NotSupportedException($"Id {id} is not supported");
        return (IComponent)Activator.CreateInstance(value2, version)!;
    }

    private static int GetId(EnumProtocolVersion version, Type type)
    {
        if ((!Components.TryGetValue(EnumProtocolVersion.All, out var value) &&
             !Components.TryGetValue(version, out value)) || !value.TryGetKey(type, out var key))
            throw new NotSupportedException("Component " + type.Name + " is not supported");
        return key;
    }

    public static IComponent ReadComponent(this IByteBuffer buffer, EnumProtocolVersion version)
    {
        var id = buffer.ReadVarInt();
        var component = GetComponent(version, id);
        component.Read(buffer);
        return component;
    }

    public static void WriteComponent(this IByteBuffer buffer, IComponent component, EnumProtocolVersion version)
    {
        buffer.WriteVarInt(GetId(version, component.GetType()));
        component.Write(buffer);
    }
}
