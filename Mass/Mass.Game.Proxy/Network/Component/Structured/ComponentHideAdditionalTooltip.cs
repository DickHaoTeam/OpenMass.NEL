using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Network.Interface;

namespace Mass.Game.Proxy.Network.Component.Structured;

[Component(EnumProtocolVersion.V1206, 14)]
public class ComponentHideAdditionalTooltip : IComponent, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public ComponentHideAdditionalTooltip(EnumProtocolVersion version)
    {
    }

    public void Read(IByteBuffer buffer)
    {
    }

    public void Write(IByteBuffer buffer)
    {
    }
}
