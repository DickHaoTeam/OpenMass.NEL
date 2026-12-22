using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Network.Interface;
using Mass.Game.Proxy.Network.Nbt;

namespace Mass.Game.Proxy.Network.Metadata;

[Metadata(EnumProtocolVersion.V1206, 6)]
public class MetadataOptionalComponent(EnumProtocolVersion version)
    : IMetadata, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public Optional<NbtTag?> Value { get; set; } = Optional<NbtTag?>.Empty();

    public void Read(IByteBuffer buffer) => Value = buffer.ReadOptional(_ => buffer.ReadNbtTag(version));

    public void Write(IByteBuffer buffer)
    {
        buffer.WriteOptional(Value, value => { buffer.WriteNbtTag(value, version); });
    }
}
