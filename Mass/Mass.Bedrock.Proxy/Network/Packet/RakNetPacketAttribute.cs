using System;

namespace Mass.Bedrock.Proxy.Network.Packet;

[AttributeUsage(AttributeTargets.Class)]
public class RakNetPacketAttribute : Attribute
{
    public readonly int[] Ids;

    public RakNetPacketAttribute(int id)
    {
        Ids = [id];
    }

    public RakNetPacketAttribute(int start, int end)
    {
        var num = end - start + 1;
        Ids = new int[num];
        for (var i = 0; i < num; i++)
        {
            Ids[i] = start + i;
        }
    }
}
