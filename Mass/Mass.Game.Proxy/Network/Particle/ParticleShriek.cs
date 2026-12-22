using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;

namespace Mass.Game.Proxy.Network.Particle;

[Particle(EnumProtocolVersion.V1206, 99)]
public class ParticleShriek : ParticleBase
{
    public ParticleShriek(EnumProtocolVersion version, int id) : base(id)
    {
    }

    public int Delay { get; set; }

    public override void Read(IByteBuffer buffer) => Delay = buffer.ReadVarInt();

    public override void Write(IByteBuffer buffer) => buffer.WriteVarInt(Delay);
}
