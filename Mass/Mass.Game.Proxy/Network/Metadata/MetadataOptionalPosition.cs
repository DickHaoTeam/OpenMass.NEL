using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Network.Interface;

namespace Mass.Game.Proxy.Network.Metadata;

[Metadata(EnumProtocolVersion.V1206, 11)]
public class MetadataOptionalPosition : IMetadata, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public MetadataOptionalPosition(EnumProtocolVersion version)
    {
    }

    public Optional<Position> Value { get; set; } = Optional<Position>.Empty();

    public void Read(IByteBuffer buffer) => Value = buffer.ReadOptional(_ => buffer.ReadPosition());

    public void Write(IByteBuffer buffer)
    {
        buffer.WriteOptional(Value, value => { buffer.WritePosition(value); });
    }
}
