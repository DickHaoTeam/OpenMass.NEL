using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Network.Component.Structured.Values;
using Mass.Game.Proxy.Network.Interface;

namespace Mass.Game.Proxy.Network.Component.Structured;

[Component(EnumProtocolVersion.V1206, 44)]
public class ComponentFireworkExplosion : IComponent, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public ComponentFireworkExplosion(EnumProtocolVersion version)
    {
    }

    public FireworkExplosion FireworkExplosion { get; set; } = new();

    public void Read(IByteBuffer buffer) => FireworkExplosion = buffer.ReadFireworkExplosion();

    public void Write(IByteBuffer buffer) => buffer.WriteFireworkExplosion(FireworkExplosion);
}
