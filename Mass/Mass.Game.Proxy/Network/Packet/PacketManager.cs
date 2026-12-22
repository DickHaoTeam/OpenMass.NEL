using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Mass.Application.Event;
using Mass.Game.Proxy.Enums;

namespace Mass.Game.Proxy.Network.Packet;

public class PacketManager
{
    public static readonly PacketManager Instance;

    private readonly ConcurrentDictionary<(Type Type, EnumProtocolVersion? Version), int> _packetIds = new();

    private readonly
        ConcurrentDictionary<(EnumConnectionState State, EnumPacketDirection Direction, EnumProtocolVersion? Version,
            int Id), Type> _packets = new();

    static PacketManager()
    {
        Instance = new PacketManager();
        Instance.LoadPackets(typeof(PacketManager).Assembly);
    }

    public void PluginChanged(EventPluginChanged pluginChanged) =>
        (pluginChanged.IsLoading ? LoadPackets : new Action<Assembly>(UnloadPackets))(pluginChanged.Assembly);

    public void LoadPackets(Assembly assembly) =>
        ProcessPackets(assembly, (s, d, v, id, t) => RegisterPacket(s, d, v, (uint)id, t));

    public void UnloadPackets(Assembly assembly) =>
        ProcessPackets(assembly, (s, d, v, id, t) => UnregisterPacket(s, d, v, (uint)id, t));

    private void ProcessPackets(object assembly,
        Action<EnumConnectionState, EnumPacketDirection, EnumProtocolVersion?, int, Type> action)
    {
        foreach (var item in (from t in ((Assembly)assembly).GetTypes()
                              where typeof(IPacket).IsAssignableFrom(t) && !t.IsInterface && !t.IsAbstract
                              select t).ToList())
        {
            var customAttribute = item.GetCustomAttribute<PacketAttribute>();
            if (customAttribute == null) continue;
            var customAttribute2 = item.GetCustomAttribute<PacketAllVersionAttribute>();
            if (customAttribute2 == null)
                foreach (var customAttribute3 in item.GetCustomAttributes<PacketVersionAttribute>())
                    action(customAttribute.State, customAttribute.Direction, customAttribute3.Version,
                        customAttribute3.Id, item);
            else
                action(customAttribute.State, customAttribute.Direction, null, customAttribute2.Id, item);
        }
    }

    private void RegisterPacket(EnumConnectionState state, EnumPacketDirection direction, EnumProtocolVersion? version,
        uint id, object type)
    {
        _packets[(state, direction, version, (int)id)] = (Type)type;
        _packetIds[((Type)type, version)] = (int)id;
    }

    private void UnregisterPacket(EnumConnectionState state, EnumPacketDirection direction,
        EnumProtocolVersion? version, uint id, object type)
    {
        _packets.TryRemove(
            new KeyValuePair<(EnumConnectionState, EnumPacketDirection, EnumProtocolVersion?, int), Type>(
                (state, direction, version, (int)id), (Type)type));
        _packetIds.TryRemove(new KeyValuePair<(Type, EnumProtocolVersion?), int>(((Type)type, version), (int)id));
    }

    public IPacket? GetPacket(EnumConnectionState state, EnumPacketDirection direction, EnumProtocolVersion version,
        int id)
    {
        if (!_packets.TryGetValue((state, direction, version, id), out var value) &&
            !_packets.TryGetValue((state, direction, null, id), out value)) return null;
        try
        {
            return Activator.CreateInstance(value, version) as IPacket;
        }
        catch
        {
        }

        return null;
    }

    public int GetPacketId(EnumProtocolVersion version, Type type)
    {
        if (!_packetIds.TryGetValue((type, version), out var value) &&
            !_packetIds.TryGetValue((type, null), out value)) return -1;
        return value;
    }
}
