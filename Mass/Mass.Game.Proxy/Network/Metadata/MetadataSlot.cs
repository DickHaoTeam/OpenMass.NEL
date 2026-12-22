using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Network.Interface;
using Mass.Game.Proxy.Network.Item;

namespace Mass.Game.Proxy.Network.Metadata;

[Metadata(EnumProtocolVersion.V1206, 7)]
public class MetadataSlot(EnumProtocolVersion version)
    : IMetadata, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public Slot? Value { get; set; }

    public void Read(IByteBuffer buffer) => Value = buffer.ReadSlot(version);

    public void Write(IByteBuffer buffer) => buffer.WriteSlot(Value, version);
}
