using System;
using DotNetty.Buffers;

namespace Mass.Game.Proxy.Network.Nbt;

public class NbtTagEnd : NbtTag
{
    public override void ReadFromBuffer(IByteBuffer buffer)
    {
    }

    public override void WriteToBuffer(IByteBuffer buffer)
    {
    }

    public override string ToJson() => throw new InvalidOperationException("TagEnd cannot serialize");

    public override string ToString()
        => "END";
}
