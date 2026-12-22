using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Network.Interface;

namespace Mass.Game.Proxy.Network.Metadata.Values;

public abstract class MetadataVarIntValue : IMetadata, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public MetadataVarIntValue(EnumProtocolVersion version)
    {
    }

    public int Value { get; set; }

    public void Read(IByteBuffer buffer) => Value = buffer.ReadVarInt();

    public void Write(IByteBuffer buffer) => buffer.WriteVarInt(Value);
}
