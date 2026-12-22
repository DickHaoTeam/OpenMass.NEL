using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Network.Interface;
using Mass.Game.Proxy.Network.Nbt;

namespace Mass.Game.Proxy.Network.Component.Structured;

[Component(EnumProtocolVersion.V1206, 0)]
public class ComponentCustomData(EnumProtocolVersion version)
    : IComponent, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public NbtTag? Data { get; set; }

    public void Read(IByteBuffer buffer) => Data = buffer.ReadNbtTag(version);

    public void Write(IByteBuffer buffer) => buffer.WriteNbtTag(Data, version);
}
