using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Network.Interface;

namespace Mass.Game.Proxy.Network.Metadata;

[Metadata(EnumProtocolVersion.V1206, 8)]
public class MetadataBoolean : IMetadata, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public MetadataBoolean(EnumProtocolVersion version)
    {
    }

    public bool Value { get; set; }

    public void Read(IByteBuffer buffer) => Value = buffer.ReadBoolean();

    public void Write(IByteBuffer buffer) => buffer.WriteBoolean(Value);
}
