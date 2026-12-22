using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Network.Interface;
using Mass.Game.Proxy.Network.Particle;

namespace Mass.Game.Proxy.Network.Metadata;

[Metadata(EnumProtocolVersion.V1206, 17)]
public class MetadataParticle(EnumProtocolVersion version)
    : IMetadata, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public ParticleBase Value { get; set; } = null!;

    public void Read(IByteBuffer buffer) => Value = buffer.ReadParticle(version);

    public void Write(IByteBuffer buffer) => buffer.WriteParticle(Value, version);
}
