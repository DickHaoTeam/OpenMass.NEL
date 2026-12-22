using DotNetty.Buffers;

namespace Mass.Game.Proxy.Network.Nbt;

public class NbtTagLong : NbtTag
{
    public NbtTagLong()
    {
    }

    public NbtTagLong(long data)
    {
        Data = data;
    }

    public long Data { get; set; }

    public override void ReadFromBuffer(IByteBuffer buffer) => Data = buffer.ReadLong();

    public override void WriteToBuffer(IByteBuffer buffer) => buffer.WriteLong(Data);

    public override string ToJson()
        => Data.ToString();

    public override string ToString()
        => Data + "L";
}
