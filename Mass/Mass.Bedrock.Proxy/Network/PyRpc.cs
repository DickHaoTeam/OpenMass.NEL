using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using Mass.Bedrock.Proxy.Network.Minecraft.Enums;
using Mass.Bedrock.Proxy.Network.Packet;
using MessagePack;

namespace Mass.Bedrock.Proxy.Network;

public static class PyRpc
{
    private static readonly MessagePackSerializerOptions Options = MessagePackSerializerOptions.Standard.WithOldSpec(true);

    public static PyRpcPacketBase? AsPyRpc(EnumPacketDirection direction, byte[] data)
    {
        if (Convert(MessagePackSerializer.Deserialize<object[]>(data, Options, default)) is not object[] array || array.Length < 2 || array[0] is not string name || array[1] is not object[] source)
        {
            return null;
        }
        var pyRpcPacket = PacketManager.Instance.GetPyRpcPacket(direction, name);
        if (pyRpcPacket == null)
        {
            return null;
        }
        pyRpcPacket.Deserialize([.. source]);
        pyRpcPacket.End = ((array.Length > 2) ? array[2] : null);
        return pyRpcPacket;
    }

    public static byte[] Serialize(PyRpcPacketBase packet)
    {
        var pyRpcPacketName = PacketManager.Instance.GetPyRpcPacketName(packet.GetType());
        if (string.IsNullOrEmpty(pyRpcPacketName))
        {
            throw new InvalidOperationException("No PyRpc name is registered for " + packet.GetType().FullName + ".");
        }
        return MessagePackSerializer.Serialize(new object?[3]
        {
            pyRpcPacketName,
            packet.Serialize(),
            packet.End
        }, Options);
    }

    public static object Convert(object input)
    {
        if (input is not byte[] bytes)
        {
            if (input is not object[] source)
            {
                if (input is not Dictionary<object, object> source2)
                {
                    return input;
                }
                return source2.Select((KeyValuePair<object, object> kvp) => new KeyValuePair<object, object>(Convert(kvp.Key), Convert(kvp.Value))).ToDictionary();
            }
            return source.Select(Convert).ToArray();
        }
        return Encoding.UTF8.GetString(bytes);
    }
}
