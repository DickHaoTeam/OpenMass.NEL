using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Network.Interface;

namespace Mass.Game.Proxy.Network.Component.Structured;

[Component(EnumProtocolVersion.V1206, 2)]
public class ComponentMaxDamage : IComponent, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public ComponentMaxDamage(EnumProtocolVersion version)
    {
    }

    public int MaxDamage { get; set; }

    public void Read(IByteBuffer buffer) => MaxDamage = buffer.ReadVarInt();

    public void Write(IByteBuffer buffer) => buffer.WriteVarInt(MaxDamage);
}
