using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Network.Interface;

namespace Mass.Game.Proxy.Network.Metadata;

[Metadata(EnumProtocolVersion.V1206, 4)]
public class MetadataString : IMetadata, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public MetadataString(EnumProtocolVersion version)
    {
    }

    public string Value { get; set; } = string.Empty;

    public void Read(IByteBuffer buffer) => Value = buffer.ReadString();

    public void Write(IByteBuffer buffer) => buffer.WriteString(Value);
}
