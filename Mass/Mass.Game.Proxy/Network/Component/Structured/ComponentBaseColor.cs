using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Network.Interface;

namespace Mass.Game.Proxy.Network.Component.Structured;

[Component(EnumProtocolVersion.V1206, 49)]
public class ComponentBaseColor : IComponent, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public ComponentBaseColor(EnumProtocolVersion version)
    {
    }

    public int DyeColorId { get; set; }

    public void Read(IByteBuffer buffer) => DyeColorId = buffer.ReadVarInt();

    public void Write(IByteBuffer buffer) => buffer.WriteVarInt(DyeColorId);
}
