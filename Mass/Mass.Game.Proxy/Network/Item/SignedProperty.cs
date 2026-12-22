using DotNetty.Buffers;
using Mass.Game.Proxy.Network.Interface;

namespace Mass.Game.Proxy.Network.Item;

public class SignedProperty : IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public SignedProperty()
    {
    }

    public SignedProperty(string name, string value, Optional<string> signature)
        : this()
    {
        Name = name;
        Value = value;
        Signature = signature;
    }

    public string Name { get; set; } = string.Empty;

    public string Value { get; set; } = string.Empty;

    public Optional<string> Signature { get; set; } = Optional<string>.Empty();

    public void Read(IByteBuffer buffer)
    {
        Name = buffer.ReadString();
        Value = buffer.ReadString();
        Signature = buffer.ReadOptional(_ => buffer.ReadString());
    }

    public void Write(IByteBuffer buffer)
    {
        buffer.WriteString(Name);
        buffer.WriteString(Value);
        buffer.WriteOptional(Signature, signature => { buffer.WriteString(signature); });
    }
}
