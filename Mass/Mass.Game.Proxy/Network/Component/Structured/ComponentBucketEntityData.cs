using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Network.Interface;
using Mass.Game.Proxy.Network.Nbt;

namespace Mass.Game.Proxy.Network.Component.Structured;

[Component(EnumProtocolVersion.V1206, 38)]
public class ComponentBucketEntityData(EnumProtocolVersion version)
    : IComponent, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public NbtTag? Tag { get; set; }

    public void Read(IByteBuffer buffer) => Tag = buffer.ReadNbtTag(version);

    public void Write(IByteBuffer buffer) => buffer.WriteNbtTag(Tag, version);
}
