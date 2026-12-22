using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Network.Interface;

namespace Mass.Game.Proxy.Network.Component.Structured;

[Component(EnumProtocolVersion.V1206, 13)]
public class ComponentCustomModelData : IComponent, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public ComponentCustomModelData(EnumProtocolVersion version)
    {
    }

    public int Value { get; set; }

    public void Read(IByteBuffer buffer) => Value = buffer.ReadVarInt();

    public void Write(IByteBuffer buffer) => buffer.WriteVarInt(Value);
}
