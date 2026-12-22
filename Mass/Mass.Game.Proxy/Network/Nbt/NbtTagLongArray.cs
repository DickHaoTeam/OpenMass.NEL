using System.Collections.Generic;
using DotNetty.Buffers;

namespace Mass.Game.Proxy.Network.Nbt;

public class NbtTagLongArray : NbtTag
{
    public NbtTagLongArray()
    {
    }

    public NbtTagLongArray(IEnumerable<long> data)
    {
        Data = [.. data];
    }

    public List<long> Data { get; set; } = [];

    public override void ReadFromBuffer(IByteBuffer buffer)
    {
        var num = buffer.ReadInt();
        for (var i = 0; i < num; i++) Data.Add(buffer.ReadLong());
    }

    public override void WriteToBuffer(IByteBuffer buffer)
    {
        buffer.WriteInt(Data.Count);
        foreach (var datum in Data) buffer.WriteLong(datum);
    }

    public override string ToJson()
        => "[" + string.Join(',', Data) + "]";

    public override string ToString()
        => "[L;" + string.Join(',', Data) + "]";
}
