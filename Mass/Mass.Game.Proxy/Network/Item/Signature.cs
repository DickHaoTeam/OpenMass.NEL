using DotNetty.Buffers;
using Mass.Game.Proxy.Network.Interface;

namespace Mass.Game.Proxy.Network.Item;

public class Signature : IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public Signature()
    {
    }

    public Signature(string argumentName, byte[] signatureBytes)
        : this()
    {
        ArgumentName = argumentName;
        SignatureBytes = signatureBytes;
    }

    public string ArgumentName { get; set; } = string.Empty;

    public byte[] SignatureBytes { get; set; } = [];

    public void Read(IByteBuffer buffer)
    {
        ArgumentName = buffer.ReadString();
        SignatureBytes = buffer.ReadAsBytes(256);
    }

    public void Write(IByteBuffer buffer)
    {
        buffer.WriteString(ArgumentName);
        buffer.WriteBytes(SignatureBytes);
    }
}
