using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;

namespace Mass.Game.Proxy.Network.Particle;

[Particle(EnumProtocolVersion.V1206, 35)]
public class ParticleSculkCharge : ParticleBase
{
    public ParticleSculkCharge(EnumProtocolVersion version, int id) : base(id)
    {
    }

    public float Roll { get; set; }

    public override void Read(IByteBuffer buffer) => Roll = buffer.ReadFloat();

    public override void Write(IByteBuffer buffer) => buffer.WriteFloat(Roll);
}
