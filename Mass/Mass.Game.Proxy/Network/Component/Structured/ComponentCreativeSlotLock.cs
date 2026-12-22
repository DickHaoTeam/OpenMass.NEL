using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Network.Interface;

namespace Mass.Game.Proxy.Network.Component.Structured;

[Component(EnumProtocolVersion.V1206, 17)]
public class ComponentCreativeSlotLock : IComponent, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public ComponentCreativeSlotLock(EnumProtocolVersion version)
    {
    }

    public void Read(IByteBuffer buffer)
    {
    }

    public void Write(IByteBuffer buffer)
    {
    }
}
