using System.Collections.Generic;
using Mass.Bedrock.Proxy.Minecraft;

namespace Mass.Bedrock.Proxy.Network.Packet;

public abstract class PyRpcPacketBase
{
    internal object? End { get; set; }

    public abstract void Serialize(List<object> payload);

    public abstract void Deserialize(List<object> payload);

    public virtual bool Handle(Connection connection)
 => false;

    public object[] Serialize()
    {
        List<object> list = [];
        Serialize(list);
        return [.. list];
    }
}
