using System.Globalization;
using DotNetty.Buffers;

namespace Mass.Game.Proxy.Network.Nbt;

public class NbtTagFloat : NbtTag
{
    public NbtTagFloat()
    {
    }

    public NbtTagFloat(float data)
    {
        Data = data;
    }

    public float Data { get; set; }

    public override void ReadFromBuffer(IByteBuffer buffer) => Data = buffer.ReadFloat();

    public override void WriteToBuffer(IByteBuffer buffer) => buffer.WriteFloat(Data);

    public override string ToJson()
        => Data.ToString(CultureInfo.GetCultureInfo("en-US"));

    public override string ToString()
        => Data.ToString(CultureInfo.GetCultureInfo("en-US")) + "f";
}
