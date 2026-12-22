using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Network.Interface;

namespace Mass.Game.Proxy.Network.Component.Structured;

[Component(EnumProtocolVersion.V1206, 4)]
public class ComponentUnbreakable : IComponent, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public ComponentUnbreakable(EnumProtocolVersion version)
    {
    }

    public bool Unbreakable { get; set; }

    public void Read(IByteBuffer buffer) => Unbreakable = buffer.ReadBoolean();

    public void Write(IByteBuffer buffer) => buffer.WriteBoolean(Unbreakable);
}
