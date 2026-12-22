using DotNetty.Buffers;

namespace Mass.Game.Proxy.Network.Nbt;

public class NbtTagInt : NbtTag
{
    public NbtTagInt()
    {
    }

    public NbtTagInt(int data)
    {
        Data = data;
    }

    public int Data { get; set; }

    public override void ReadFromBuffer(IByteBuffer buffer) => Data = buffer.ReadInt();

    public override void WriteToBuffer(IByteBuffer buffer) => buffer.WriteInt(Data);

    public override string ToJson()
        => Data.ToString();

    public override string ToString()
        => Data.ToString();
}
