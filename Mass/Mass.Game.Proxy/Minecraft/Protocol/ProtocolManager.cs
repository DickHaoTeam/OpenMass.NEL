using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Mass.Application.Event;
using Mass.Domain.Value;

namespace Mass.Game.Proxy.Minecraft.Protocol;

public static class ProtocolManager
{
    private static readonly Dictionary<string, ProtocolRecord> _registerProtocols = [];

    private static readonly ConcurrentDictionary<int, Protocol?> _protocols = new();

    public static void PluginChanged(EventPluginChanged pluginChanged) =>
        (pluginChanged.IsLoading ? LoadProtocols : new Action<Assembly>(UnloadProtocols))(pluginChanged.Assembly);

    private static void LoadProtocols(object assembly) => ProcessProtocols(assembly, RegisterProtocol);

    private static void UnloadProtocols(object assembly) => ProcessProtocols(assembly,
        (id, type, hasGame) => UnregisterProtocol(id, type, (byte)(hasGame ? 1 : 0)));

    private static void ProcessProtocols(object assembly, Action<string, Type, bool> action)
    {
        foreach (var item in (from t in ((Assembly)assembly).GetTypes()
                              where typeof(Protocol).IsAssignableFrom(t) && !t.IsInterface && !t.IsAbstract
                              select t).ToList())
        {
            var customAttribute = item.GetCustomAttribute<ProtocolAttribute>();
            if (customAttribute != null) action(customAttribute.GameId, item, customAttribute.HasGame);
        }
    }

    public static void RegisterProtocol(string gameId, Type type, bool hasGame) =>
        _registerProtocols[gameId] = new ProtocolRecord(type, hasGame);

    public static void UnregisterProtocol(string gameId) => UnregisterProtocol(gameId, null, 0);

    private static void UnregisterProtocol(object gameId, object? type, byte hasGame) =>
        _registerProtocols.Remove((string)gameId);

    public static Protocol? CreateProtocol(Minecraft minecraft)
    {
        if (_registerProtocols.TryGetValue(minecraft.Connection.Proxy.GameId, out var value))
        {
            if (Activator.CreateInstance(value.Type) is not Protocol protocol) return null;
            protocol.Init(minecraft);
            var section = minecraft.Connection.Proxy.Section;
            ConfigValue.InitValue(protocol);
            if (section != null) ConfigValue.SetValue(protocol, section);
            ProtocolEventBus.Instance.Register(protocol);
            return protocol;
        }

        return null;
    }

    public static void DisposeProtocol(Minecraft minecraft)
    {
        _protocols.Remove(minecraft.Connection.Id, out var value);
        if (value != null)
        {
            ProtocolEventBus.Instance.Unregister(value);
            value.Dispose();
        }
    }

    public static List<ConfigValue>? GetValue(string gameId)
    {
        if (!_registerProtocols.TryGetValue(gameId, out var value)) return null;
        return ConfigValue.Get(value.Type);
    }

    public static string[] GetAvailableGameIds()
        => [.. _registerProtocols.Keys.Where(i => !i.StartsWith("protocol"))];

    public static bool HasGame(string gameId)
    {
        if (!_registerProtocols.TryGetValue(gameId, out var value)) return false;
        return value.HasGame;
    }
}
