using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;

namespace Mass.Game.Proxy.Network.Particle;

[Particle(EnumProtocolVersion.V1206, 1, 2, 28, 105)]
public class ParticleBlock : ParticleBase
{
    public ParticleBlock(EnumProtocolVersion version, int id) : base(id)
    {
    }

    public int BlockState { get; set; }

    public override void Read(IByteBuffer buffer) => BlockState = buffer.ReadVarInt();

    public override void Write(IByteBuffer buffer) => buffer.WriteVarInt(BlockState);
}
