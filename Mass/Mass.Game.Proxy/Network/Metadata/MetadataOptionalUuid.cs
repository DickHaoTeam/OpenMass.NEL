using System;
using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Network.Interface;

namespace Mass.Game.Proxy.Network.Metadata;

[Metadata(EnumProtocolVersion.V1206, 13)]
public class MetadataOptionalUuid(EnumProtocolVersion version)
    : IMetadata, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public Optional<Guid> Value { get; set; } = Optional<Guid>.Empty();

    public void Read(IByteBuffer buffer) => Value = buffer.ReadOptional(_ => buffer.ReadUuid(version));

    public void Write(IByteBuffer buffer)
    {
        buffer.WriteOptional(Value, value => { buffer.WriteUuid(value, version); });
    }
}
