using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Mass.Application.Event;
using Mass.Bedrock.Proxy.Network.Minecraft.Enums;
using Mass.Bedrock.Proxy.Network.RakNet.Exceptions;

namespace Mass.Bedrock.Proxy.Network.Packet;

public class PacketManager
{
    public static readonly PacketManager Instance = new();

    private readonly ConcurrentDictionary<int, Type> _rakNetId2Type = new();

    private readonly ConcurrentDictionary<Type, int> _rakNetType2Id = new();

    private readonly ConcurrentDictionary<EnumPacketDirection, ConcurrentDictionary<uint, Type>> _id2Type = new();

    private readonly ConcurrentDictionary<Type, uint> _type2Id = new();

    private readonly ConcurrentDictionary<EnumPacketDirection, ConcurrentDictionary<string, Type>> _pyRpcName2Type = new();

    private readonly ConcurrentDictionary<Type, string> _pyRpcType2Name = new();

    private PacketManager()
    {
        LoadRakNetPackets(typeof(PacketManager).Assembly);
        LoadPackets(typeof(PacketManager).Assembly);
        LoadPyRpcPackets(typeof(PacketManager).Assembly);
    }

    public void PluginChanged(EventPluginChanged pluginChanged)
    {
        (pluginChanged.IsLoading ? new Action<Assembly>(LoadRakNetPackets) : new Action<Assembly>(UnloadRakNetPackets))(pluginChanged.Assembly);
        (pluginChanged.IsLoading ? new Action<Assembly>(LoadPackets) : new Action<Assembly>(UnloadPackets))(pluginChanged.Assembly);
    }

    public void LoadRakNetPackets(Assembly assembly)
    {
        ProcessRakNetPackets(assembly, RegisterRakNetPacket);
    }

    public void LoadPackets(Assembly assembly)
    {
        ProcessPackets(assembly, RegisterPacket);
    }

    public void LoadPyRpcPackets(Assembly assembly)
    {
        ProcessPyRpcPackets(assembly, RegisterPyRpcPacket);
    }

    public void UnloadRakNetPackets(Assembly assembly)
    {
        ProcessRakNetPackets(assembly, UnregisterRakNetPacket);
    }

    public void UnloadPackets(Assembly assembly)
    {
        ProcessPackets(assembly, UnregisterPacket);
    }

    public void UnloadPyRpcPackets(Assembly assembly)
    {
        ProcessPyRpcPackets(assembly, UnregisterPyRpcPacket);
    }

    private void RegisterRakNetPacket(int id, Type type)
    {
        _rakNetId2Type.TryAdd(id, type);
        _rakNetType2Id.TryAdd(type, id);
    }

    private void RegisterPacket(uint id, EnumPacketDirection direction, Type type)
    {
        if (!_id2Type.TryGetValue(direction, out var value))
        {
            value = new ConcurrentDictionary<uint, Type>();
        }
        _id2Type[direction] = value;
        value[id] = type;
        _type2Id[type] = id;
    }

    private void RegisterPyRpcPacket(string id, EnumPacketDirection direction, Type type)
    {
        if (!_pyRpcName2Type.TryGetValue(direction, out var value))
        {
            value = new ConcurrentDictionary<string, Type>();
        }
        _pyRpcName2Type[direction] = value;
        value[id] = type;
        _pyRpcType2Name[type] = id;
    }

    private void UnregisterRakNetPacket(int id, Type type)
    {
        _rakNetId2Type.Remove(id, out _);
        _rakNetType2Id.Remove(type, out _);
    }

    private void UnregisterPacket(uint id, EnumPacketDirection direction, Type type)
    {
        _type2Id.Remove(type, out _);
        if (_id2Type.TryGetValue(direction, out var value2))
        {
            value2.Remove(id, out _);
        }
    }

    private void UnregisterPyRpcPacket(string id, EnumPacketDirection direction, Type type)
    {
        _pyRpcType2Name.Remove(type, out _);
        if (_pyRpcName2Type.TryGetValue(direction, out var value2))
        {
            value2.Remove(id, out _);
        }
    }

    private static void ProcessRakNetPackets(Assembly assembly, Action<int, Type> action)
    {
        foreach (var item in (from t in assembly.GetTypes()
                              where typeof(IRakNetPacket).IsAssignableFrom(t) && !t.IsInterface && !t.IsAbstract
                              select t).ToList())
        {
            var customAttribute = item.GetCustomAttribute<RakNetPacketAttribute>();
            if (customAttribute != null)
            {
                var ids = customAttribute.Ids;
                foreach (var arg in ids)
                {
                    action(arg, item);
                }
            }
        }
    }

    private static void ProcessPackets(Assembly assembly, Action<uint, EnumPacketDirection, Type> action)
    {
        foreach (var item in (from t in assembly.GetTypes()
                              where typeof(PacketBase).IsAssignableFrom(t) && !t.IsInterface && !t.IsAbstract
                              select t).ToList())
        {
            PacketAttribute[] array = [.. item.GetCustomAttributes<PacketAttribute>()];
            foreach (var packetAttribute in array)
            {
                action(packetAttribute.Id, packetAttribute.Direction, item);
            }
        }
    }

    private static void ProcessPyRpcPackets(Assembly assembly, Action<string, EnumPacketDirection, Type> action)
    {
        foreach (var item in (from t in assembly.GetTypes()
                              where typeof(PyRpcPacketBase).IsAssignableFrom(t) && !t.IsInterface && !t.IsAbstract
                              select t).ToList())
        {
            PyRpcPacketAttribute[] array = [.. item.GetCustomAttributes<PyRpcPacketAttribute>()];
            foreach (var pyRpcPacketAttribute in array)
            {
                action(pyRpcPacketAttribute.Name, pyRpcPacketAttribute.Direction, item);
            }
        }
    }

    public IRakNetPacket GetRakNetPacket(int id)
    {
        if (!_rakNetId2Type.TryGetValue(id, out var value))
        {
            BedrockProxy.Logger.Error("Unknown RakNet packet id: {Id}", id);
            throw new RakNetException("Unknown RakNet packet id: " + id);
        }
        return (IRakNetPacket)Activator.CreateInstance(value)!;
    }

    public PacketBase? GetPacket(EnumPacketDirection direction, uint id)
    {
        if (!_id2Type.TryGetValue(direction, out var value))
        {
            return null;
        }
        if (!value.TryGetValue(id, out var value2))
        {
            return null;
        }
        try
        {
            return Activator.CreateInstance(value2) as PacketBase;
        }
        catch
        {
            return null;
        }
    }

    public PyRpcPacketBase? GetPyRpcPacket(EnumPacketDirection direction, string name)
    {
        if (!_pyRpcName2Type.TryGetValue(direction, out var value))
        {
            return null;
        }
        if (!value.TryGetValue(name, out var value2))
        {
            return null;
        }
        try
        {
            return Activator.CreateInstance(value2) as PyRpcPacketBase;
        }
        catch
        {
            return null;
        }
    }

    public int GetRakNetPacketId(Type type)
 => _rakNetType2Id.GetValueOrDefault(type, -1);

    public uint GetPacketId(Type type)
 => _type2Id.GetValueOrDefault(type);

    public string? GetPyRpcPacketName(Type type)
 => _pyRpcType2Name.GetValueOrDefault(type);
}
