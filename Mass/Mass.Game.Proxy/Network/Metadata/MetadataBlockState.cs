using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Network.Interface;

namespace Mass.Game.Proxy.Network.Metadata;

[Metadata(EnumProtocolVersion.V1206, 14)]
public class MetadataBlockState : IMetadata, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public MetadataBlockState(EnumProtocolVersion version)
    {
    }

    public int Value { get; set; }

    public void Read(IByteBuffer buffer) => Value = buffer.ReadVarInt();

    public void Write(IByteBuffer buffer) => buffer.WriteVarInt(Value);
}
