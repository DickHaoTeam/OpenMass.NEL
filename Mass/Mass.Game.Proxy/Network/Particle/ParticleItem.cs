using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Network.Item;

namespace Mass.Game.Proxy.Network.Particle;

[Particle(EnumProtocolVersion.V1206, 44)]
public class ParticleItem(EnumProtocolVersion version, int id) : ParticleBase(id)
{
    public Slot? Item { get; set; }

    public override void Read(IByteBuffer buffer) => Item = buffer.ReadSlot(version);

    public override void Write(IByteBuffer buffer) => buffer.WriteSlot(Item, version);
}
