using System.Collections.Generic;
using System.Linq;
using DotNetty.Buffers;
using Mass.Common.Extensions;

namespace Mass.Game.Proxy.Network.Nbt;

public class NbtTagByteArray : NbtTag
{
    public NbtTagByteArray()
    {
    }

    public NbtTagByteArray(IEnumerable<byte> data)
    {
        Data = [.. data];
    }

    public byte[] Data { get; set; } = [];

    public override void ReadFromBuffer(IByteBuffer buffer) => Data = buffer.ReadAsBytes(buffer.ReadInt());

    public override void WriteToBuffer(IByteBuffer buffer)
    {
        buffer.WriteInt(Data.Length);
        buffer.WriteBytes(Data);
    }

    public override string ToJson()
        => Data.ToHex(true);

    public override string ToString()
        => "[B;" + string.Join(',', Data.Select(d => $"{d}B")) + "]";
}
