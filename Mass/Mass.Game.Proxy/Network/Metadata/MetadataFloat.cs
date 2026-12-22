using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Network.Interface;

namespace Mass.Game.Proxy.Network.Metadata;

[Metadata(EnumProtocolVersion.V1206, 3)]
public class MetadataFloat : IMetadata, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public MetadataFloat(EnumProtocolVersion version)
    {
    }

    public float Value { get; set; }

    public void Read(IByteBuffer buffer) => Value = buffer.ReadFloat();

    public void Write(IByteBuffer buffer) => buffer.WriteFloat(Value);
}
