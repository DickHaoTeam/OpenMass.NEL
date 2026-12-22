using DotNetty.Buffers;
using Mass.Game.Proxy.Network.Interface;

namespace Mass.Game.Proxy.Network.Component.Structured.Values;

public class Property : IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public Property()
    {
    }

    public Property(string name, bool isExactMatch, string exactValue, string minValue, string maxValue)
        : this()
    {
        Name = name;
        IsExactMatch = isExactMatch;
        ExactValue = exactValue;
        MinValue = minValue;
        MaxValue = maxValue;
    }

    public string Name { get; set; } = string.Empty;

    public bool IsExactMatch { get; set; }

    public string ExactValue { get; set; } = string.Empty;

    public string MinValue { get; set; } = string.Empty;

    public string MaxValue { get; set; } = string.Empty;

    public void Read(IByteBuffer buffer)
    {
        Name = buffer.ReadString();
        IsExactMatch = buffer.ReadBoolean();
        ExactValue = IsExactMatch ? buffer.ReadString() : string.Empty;
        MinValue = IsExactMatch ? string.Empty : buffer.ReadString();
        MaxValue = IsExactMatch ? string.Empty : buffer.ReadString();
    }

    public void Write(IByteBuffer buffer)
    {
        buffer.WriteString(Name);
        buffer.WriteBoolean(IsExactMatch);
        if (IsExactMatch)
        {
            buffer.WriteString(ExactValue);
            return;
        }

        buffer.WriteString(MinValue);
        buffer.WriteString(MaxValue);
    }
}
