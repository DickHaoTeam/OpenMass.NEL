using System.Collections.Generic;
using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Network.Interface;
using Mass.Game.Proxy.Network.Particle;

namespace Mass.Game.Proxy.Network.Metadata;

[Metadata(EnumProtocolVersion.V1206, 18)]
public class MetadataParticles(EnumProtocolVersion version)
    : IMetadata, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public List<ParticleBase> Value { get; set; } = [];

    public void Read(IByteBuffer buffer) => Value = buffer.ReadPrefixedArray(_ => buffer.ReadParticle(version));

    public void Write(IByteBuffer buffer)
    {
        buffer.WritePrefixedArray(Value, particle => { buffer.WriteParticle(particle, version); });
    }
}
