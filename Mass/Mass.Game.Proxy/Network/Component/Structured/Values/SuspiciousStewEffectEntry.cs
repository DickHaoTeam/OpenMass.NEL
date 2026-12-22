using System.Collections.Generic;
using DotNetty.Buffers;
using Mass.Game.Proxy.Network.Interface;

namespace Mass.Game.Proxy.Network.Component.Structured.Values;

public class SuspiciousStewEffectEntry : IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public SuspiciousStewEffectEntry()
    {
    }

    public SuspiciousStewEffectEntry(Optional<List<int>> effect, int duration)
        : this()
    {
        Effect = effect;
        Duration = duration;
    }

    public Optional<List<int>> Effect { get; set; } = Optional<List<int>>.Empty();

    public int Duration { get; set; }

    public void Read(IByteBuffer buffer)
    {
        Effect = buffer.ReadOptional(_ => buffer.ReadPrefixedArray(byteBuffer => buffer.ReadVarInt()));
        Duration = buffer.ReadVarInt();
    }

    public void Write(IByteBuffer buffer)
    {
        buffer.WriteOptional(Effect,
            potionId => { buffer.WritePrefixedArray(potionId, id => { buffer.WriteVarInt(id); }); });
        buffer.WriteVarInt(Duration);
    }
}
