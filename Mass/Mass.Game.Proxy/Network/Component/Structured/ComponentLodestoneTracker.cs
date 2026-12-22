using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Network.Interface;
using Mass.Game.Proxy.Network.Item;

namespace Mass.Game.Proxy.Network.Component.Structured;

[Component(EnumProtocolVersion.V1206, 43)]
public class ComponentLodestoneTracker : IComponent, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public ComponentLodestoneTracker(EnumProtocolVersion version)
    {
    }

    public Optional<GlobalPos> Target { get; set; } = Optional<GlobalPos>.Empty();

    public bool Tracked { get; set; }

    public void Read(IByteBuffer buffer)
    {
        Target = buffer.ReadOptional(_ => buffer.ReadGlobalPos());
        Tracked = buffer.ReadBoolean();
    }

    public void Write(IByteBuffer buffer)
    {
        buffer.WriteOptional(Target, target => { buffer.WriteGlobalPos(target); });
        buffer.WriteBoolean(Tracked);
    }
}
