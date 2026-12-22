using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;

namespace Mass.Game.Proxy.Network.Particle;

[Particle(EnumProtocolVersion.V1206, 14)]
public class ParticleDustColorTransition : ParticleBase
{
    public ParticleDustColorTransition(EnumProtocolVersion version, int id) : base(id)
    {
    }

    public float FromRed { get; set; }

    public float FromGreen { get; set; }

    public float FromBlue { get; set; }

    public float ToRed { get; set; }

    public float ToGreen { get; set; }

    public float ToBlue { get; set; }

    public float Scale { get; set; }

    public override void Read(IByteBuffer buffer)
    {
        FromRed = buffer.ReadFloat();
        FromGreen = buffer.ReadFloat();
        FromBlue = buffer.ReadFloat();
        ToRed = buffer.ReadFloat();
        ToGreen = buffer.ReadFloat();
        ToBlue = buffer.ReadFloat();
        Scale = buffer.ReadFloat();
    }

    public override void Write(IByteBuffer buffer)
    {
        buffer.WriteFloat(FromRed);
        buffer.WriteFloat(FromGreen);
        buffer.WriteFloat(FromBlue);
        buffer.WriteFloat(ToRed);
        buffer.WriteFloat(ToGreen);
        buffer.WriteFloat(ToBlue);
        buffer.WriteFloat(Scale);
    }
}
