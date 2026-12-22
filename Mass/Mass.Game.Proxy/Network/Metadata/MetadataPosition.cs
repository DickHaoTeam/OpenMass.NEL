using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Network.Interface;

namespace Mass.Game.Proxy.Network.Metadata;

[Metadata(EnumProtocolVersion.V1206, 10)]
public class MetadataPosition : IMetadata, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public MetadataPosition(EnumProtocolVersion version)
    {
    }

    public Position Value { get; set; }

    public void Read(IByteBuffer buffer) => Value = buffer.ReadPosition();

    public void Write(IByteBuffer buffer) => buffer.WritePosition(Value);
}
