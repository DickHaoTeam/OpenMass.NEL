using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Network.Interface;
using Mass.Game.Proxy.Network.Nbt;

namespace Mass.Game.Proxy.Network.Metadata;

[Metadata(EnumProtocolVersion.V1206, 16)]
public class MetadataCompoundTag(EnumProtocolVersion version)
    : IMetadata, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public NbtTag? Value { get; set; }

    public void Read(IByteBuffer buffer) => Value = buffer.ReadNbtTag(version);

    public void Write(IByteBuffer buffer) => buffer.WriteNbtTag(Value, version);
}
