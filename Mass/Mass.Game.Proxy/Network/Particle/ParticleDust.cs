using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;

namespace Mass.Game.Proxy.Network.Particle;

[Particle(EnumProtocolVersion.V1206, 13)]
public class ParticleDust : ParticleBase
{
    public ParticleDust(EnumProtocolVersion version, int id) : base(id)
    {
    }

    public float Red { get; set; }

    public float Green { get; set; }

    public float Blue { get; set; }

    public float Scale { get; set; }

    public override void Read(IByteBuffer buffer)
    {
        Red = buffer.ReadFloat();
        Green = buffer.ReadFloat();
        Blue = buffer.ReadFloat();
        Scale = buffer.ReadFloat();
    }

    public override void Write(IByteBuffer buffer)
    {
        buffer.WriteFloat(Red);
        buffer.WriteFloat(Green);
        buffer.WriteFloat(Blue);
        buffer.WriteFloat(Scale);
    }
}
