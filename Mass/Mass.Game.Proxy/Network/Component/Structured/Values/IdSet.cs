using System.Collections.Generic;
using DotNetty.Buffers;
using Mass.Game.Proxy.Network.Interface;

namespace Mass.Game.Proxy.Network.Component.Structured.Values;

public class IdSet : IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public IdSet()
    {
    }

    public IdSet(int type, string tagName, List<int> ids)
    {
        Type = type;
        TagName = tagName;
        Ids = ids;
    }

    public int Type { get; set; }

    public string TagName { get; set; } = string.Empty;

    public List<int> Ids { get; set; } = [];

    public void Read(IByteBuffer buffer)
    {
        Type = buffer.ReadVarInt();
        TagName = Type == 0 ? buffer.ReadString() : string.Empty;
        if (Type != 0)
            for (var i = 1; i < Type; i++)
                Ids.Add(buffer.ReadVarInt());
    }

    public void Write(IByteBuffer buffer)
    {
        buffer.WriteVarInt(Type);
        if (Type == 0)
        {
            buffer.WriteString(TagName);
            return;
        }

        foreach (var id in Ids) buffer.WriteVarInt(id);
    }
}
