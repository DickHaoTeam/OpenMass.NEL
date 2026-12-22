using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Network.Interface;
using Mass.Game.Proxy.Network.Item;

namespace Mass.Game.Proxy.Network.Metadata;

[Metadata(EnumProtocolVersion.V1206, 25)]
public class MetadataOptionalGlobalPos : IMetadata, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public MetadataOptionalGlobalPos(EnumProtocolVersion version)
    {
    }

    public Optional<GlobalPos> Value { get; set; } = Optional<GlobalPos>.Empty();

    public void Read(IByteBuffer buffer) => Value = buffer.ReadOptional(_ => buffer.ReadGlobalPos());

    public void Write(IByteBuffer buffer)
    {
        buffer.WriteOptional(Value, value => { buffer.WriteGlobalPos(value); });
    }
}
