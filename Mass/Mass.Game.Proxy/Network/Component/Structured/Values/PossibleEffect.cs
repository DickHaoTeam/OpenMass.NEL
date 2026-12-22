using DotNetty.Buffers;
using Mass.Game.Proxy.Network.Interface;

namespace Mass.Game.Proxy.Network.Component.Structured.Values;

public class PossibleEffect : IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public PossibleEffect()
    {
    }

    public PossibleEffect(PotionEffect potionEffect, float probability)
        : this()
    {
        PotionEffect = potionEffect;
        Probability = probability;
    }

    public PotionEffect PotionEffect { get; set; } = new();

    public float Probability { get; set; }

    public void Read(IByteBuffer buffer)
    {
        PotionEffect = buffer.ReadPotionEffect();
        Probability = buffer.ReadFloat();
    }

    public void Write(IByteBuffer buffer)
    {
        buffer.WritePotionEffect(PotionEffect);
        buffer.WriteFloat(Probability);
    }
}
