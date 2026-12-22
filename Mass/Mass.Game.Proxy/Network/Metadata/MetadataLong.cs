using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Network.Interface;

namespace Mass.Game.Proxy.Network.Metadata;

[Metadata(EnumProtocolVersion.V1206, 2)]
public class MetadataLong : IMetadata, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public MetadataLong(EnumProtocolVersion version)
    {
    }

    public long Value { get; set; }

    public void Read(IByteBuffer buffer) => Value = buffer.ReadVarLong();

    public void Write(IByteBuffer buffer) => buffer.WriteVarLong(Value);
}
