using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Network.Interface;

namespace Mass.Game.Proxy.Network.Component.Structured;

[Component(EnumProtocolVersion.V1206, 16)]
public class ComponentRepairCost : IComponent, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public ComponentRepairCost(EnumProtocolVersion version)
    {
    }

    public int Cost { get; set; }

    public void Read(IByteBuffer buffer) => Cost = buffer.ReadVarInt();

    public void Write(IByteBuffer buffer) => buffer.WriteVarInt(Cost);
}
