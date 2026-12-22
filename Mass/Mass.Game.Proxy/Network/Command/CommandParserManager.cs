using System;
using System.Collections.Concurrent;
using System.Linq;
using System.Reflection;
using Mass.Application.Event;
using Mass.Common.Helpers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Network.Command.Parsers;
using Mass.Game.Proxy.Network.Packet;

namespace Mass.Game.Proxy.Network.Command;

public class CommandParserManager
{
    public static readonly CommandParserManager Instance;

    private readonly ConcurrentDictionary<EnumProtocolVersion, BiDictionary<int, Type>> Parsers = new();

    static CommandParserManager()
    {
        Instance = new CommandParserManager();
        Instance.LoadParsers(typeof(CommandParserManager).Assembly);
    }

    public IParser? GetParser(int parser, EnumProtocolVersion version)
    {
        if (!Parsers.TryGetValue(version, out var value)) throw new NotSupportedException();
        if (!value.TryGetValue(parser, out var value2)) return null;
        return Activator.CreateInstance(value2) as IParser;
    }

    public void PluginChanged(EventPluginChanged pluginChanged) =>
        (pluginChanged.IsLoading ? LoadParsers : new Action<Assembly>(UnloadParsers))(pluginChanged.Assembly);

    public void LoadParsers(Assembly assembly) =>
        ProcessParsers(assembly, (v, id, t) => RegisterParsers(v, (uint)id, t));

    public void UnloadParsers(Assembly assembly) =>
        ProcessParsers(assembly, (v, id, t) => UnregisterParsers(v, (uint)id, t));

    private void ProcessParsers(object assembly, Action<EnumProtocolVersion, int, Type> action)
    {
        foreach (var item in (from t in ((Assembly)assembly).GetTypes()
                              where typeof(IParser).IsAssignableFrom(t) && !t.IsInterface && !t.IsAbstract
                              select t).ToList())
            foreach (var customAttribute in item.GetCustomAttributes<PacketVersionAttribute>())
                action(customAttribute.Version, customAttribute.Id, item);
    }

    private void RegisterParsers(EnumProtocolVersion version, uint id, object type)
    {
        if (!Parsers.TryGetValue(version, out var value))
        {
            value = [];
            Parsers[version] = value;
        }

        value[(int)id] = (Type)type;
    }

    private void UnregisterParsers(EnumProtocolVersion version, uint id, object type)
    {
        if (Parsers.TryGetValue(version, out var value)) value.RemoveByKey((int)id);
    }
}
