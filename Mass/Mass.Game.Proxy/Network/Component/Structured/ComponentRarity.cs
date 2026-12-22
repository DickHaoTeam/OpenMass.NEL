using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Network.Interface;

namespace Mass.Game.Proxy.Network.Component.Structured;

[Component(EnumProtocolVersion.V1206, 8)]
public class ComponentRarity : IComponent, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public ComponentRarity(EnumProtocolVersion version)
    {
    }

    public int Rarity { get; set; }

    public void Read(IByteBuffer buffer) => Rarity = buffer.ReadVarInt();

    public void Write(IByteBuffer buffer) => buffer.WriteVarInt(Rarity);
}
