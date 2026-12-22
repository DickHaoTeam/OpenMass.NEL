using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;

namespace Mass.Game.Proxy.Network.Particle;

[Particle(EnumProtocolVersion.V1206, 20)]
public class ParticleColor : ParticleBase
{
    public ParticleColor(EnumProtocolVersion version, int id) : base(id)
    {
    }

    public int Color { get; set; }

    public override void Read(IByteBuffer buffer) => Color = buffer.ReadInt();

    public override void Write(IByteBuffer buffer) => buffer.WriteInt(Color);
}
