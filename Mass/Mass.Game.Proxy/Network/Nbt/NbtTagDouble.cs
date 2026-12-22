using System.Globalization;
using DotNetty.Buffers;

namespace Mass.Game.Proxy.Network.Nbt;

public class NbtTagDouble : NbtTag
{
    public NbtTagDouble()
    {
    }

    public NbtTagDouble(double data)
    {
        Data = data;
    }

    public double Data { get; set; }

    public override void ReadFromBuffer(IByteBuffer buffer) => Data = buffer.ReadDouble();

    public override void WriteToBuffer(IByteBuffer buffer) => buffer.WriteDouble(Data);

    public override string ToJson()
        => Data.ToString(CultureInfo.GetCultureInfo("en-US"));

    public override string ToString()
        => Data.ToString(CultureInfo.GetCultureInfo("en-US")) + "d";
}
