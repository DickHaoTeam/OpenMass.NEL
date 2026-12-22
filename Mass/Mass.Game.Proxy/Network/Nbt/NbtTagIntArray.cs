using System.Collections.Generic;
using System.Linq;
using DotNetty.Buffers;

namespace Mass.Game.Proxy.Network.Nbt;

public class NbtTagIntArray : NbtTag
{
    public NbtTagIntArray()
    {
    }

    public NbtTagIntArray(IEnumerable<int> data)
    {
        Data = [.. data];
    }

    public List<int> Data { get; set; } = [];

    public override void ReadFromBuffer(IByteBuffer buffer)
    {
        var num = buffer.ReadInt();
        for (var i = 0; i < num; i++) Data.Add(buffer.ReadInt());
    }

    public override void WriteToBuffer(IByteBuffer buffer)
    {
        buffer.WriteInt(Data.Count);
        foreach (var datum in Data) buffer.WriteInt(datum);
    }

    public override string ToJson()
        => "[" + string.Join(',', Data.Select(d => d.ToString())) + "]";

    public override string ToString()
        => "[I;" + string.Join(',', Data) + "]";
}
