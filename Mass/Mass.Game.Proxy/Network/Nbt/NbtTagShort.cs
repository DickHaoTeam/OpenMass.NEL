using DotNetty.Buffers;

namespace Mass.Game.Proxy.Network.Nbt;

public class NbtTagShort : NbtTag
{
    public NbtTagShort()
    {
    }

    public NbtTagShort(short data)
    {
        Data = data;
    }

    public short Data { get; set; }

    public override void ReadFromBuffer(IByteBuffer buffer) => Data = buffer.ReadShort();

    public override void WriteToBuffer(IByteBuffer buffer) => buffer.WriteShort(Data);

    public override string ToJson()
        => Data.ToString();

    public override string ToString()
        => Data + "s";
}
