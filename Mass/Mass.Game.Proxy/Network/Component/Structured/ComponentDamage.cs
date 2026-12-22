using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Network.Interface;

namespace Mass.Game.Proxy.Network.Component.Structured;

[Component(EnumProtocolVersion.V1206, 3)]
public class ComponentDamage : IComponent, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public ComponentDamage(EnumProtocolVersion version)
    {
    }

    public int Damage { get; set; }

    public void Read(IByteBuffer buffer) => Damage = buffer.ReadVarInt();

    public void Write(IByteBuffer buffer) => buffer.WriteVarInt(Damage);
}
