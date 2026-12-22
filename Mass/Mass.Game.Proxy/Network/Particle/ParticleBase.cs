using DotNetty.Buffers;
using Mass.Game.Proxy.Network.Interface;

namespace Mass.Game.Proxy.Network.Particle;

public abstract class ParticleBase(int id) : IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public int TypeId { get; } = id;

    public virtual void Read(IByteBuffer buffer)
    {
    }

    public virtual void Write(IByteBuffer buffer)
    {
    }
}
