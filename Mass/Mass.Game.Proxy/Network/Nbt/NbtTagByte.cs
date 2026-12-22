using DotNetty.Buffers;

namespace Mass.Game.Proxy.Network.Nbt;

public class NbtTagByte : NbtTag
{
    public NbtTagByte()
    {
    }

    public NbtTagByte(byte data)
    {
        Data = data;
    }

    public byte Data { get; set; }

    public override void ReadFromBuffer(IByteBuffer buffer) => Data = buffer.ReadByte();

    public override void WriteToBuffer(IByteBuffer buffer) => buffer.WriteByte(Data);

    public override string ToJson()
        => Data.ToString();

    public override string ToString()
        => $"{Data}b";
}
