using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Network.Interface;

namespace Mass.Game.Proxy.Network.Metadata;

[Metadata(EnumProtocolVersion.V1206, 0)]
public class MetadataByte : IMetadata, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public MetadataByte(EnumProtocolVersion version)
    {
    }

    public byte Value { get; set; }

    public void Read(IByteBuffer buffer) => Value = buffer.ReadByte();

    public void Write(IByteBuffer buffer) => buffer.WriteByte(Value);
}
