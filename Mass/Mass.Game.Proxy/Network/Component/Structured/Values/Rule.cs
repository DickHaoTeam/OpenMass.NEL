using DotNetty.Buffers;
using Mass.Game.Proxy.Network.Interface;

namespace Mass.Game.Proxy.Network.Component.Structured.Values;

public class Rule : IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public Rule()
    {
    }

    public Rule(IdSet blocks, Optional<float> speed, Optional<bool> correctForDrops)
        : this()
    {
        Blocks = blocks;
        Speed = speed;
        CorrectForDrops = correctForDrops;
    }

    public IdSet Blocks { get; set; } = new();

    public Optional<float> Speed { get; set; } = Optional<float>.Empty();

    public Optional<bool> CorrectForDrops { get; set; } = Optional<bool>.Empty();

    public void Read(IByteBuffer buffer)
    {
        Blocks = buffer.ReadIdSet();
        Speed = buffer.ReadOptional(_ => buffer.ReadFloat());
        CorrectForDrops = buffer.ReadOptional(_ => buffer.ReadBoolean());
    }

    public void Write(IByteBuffer buffer)
    {
        buffer.WriteIdSet(Blocks);
        buffer.WriteOptional(Speed, speed => { buffer.WriteFloat(speed); });
        buffer.WriteOptional(CorrectForDrops, correctForDrops => { buffer.WriteBoolean(correctForDrops); });
    }
}
