using DotNetty.Buffers;
using Mass.Game.Proxy.Network.Interface;

namespace Mass.Game.Proxy.Network.Component.Structured.Values;

public class PotionEffect : IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public PotionEffect()
    {
    }

    public PotionEffect(int effectId, int amplifier, int duration, bool ambient, bool visible, bool showIcon,
        Optional<PotionEffect> hidden)
        : this()
    {
        EffectId = effectId;
        Amplifier = amplifier;
        Duration = duration;
        Visible = visible;
        ShowIcon = showIcon;
        Hidden = hidden;
    }

    public int EffectId { get; set; }

    public int Amplifier { get; set; }

    public int Duration { get; set; }

    public bool Ambient { get; set; }

    public bool Visible { get; set; }

    public bool ShowIcon { get; set; }

    public Optional<PotionEffect> Hidden { get; set; } = Optional<PotionEffect>.Empty();

    public void Read(IByteBuffer buffer)
    {
        EffectId = buffer.ReadVarInt();
        Amplifier = buffer.ReadVarInt();
        Duration = buffer.ReadVarInt();
        Ambient = buffer.ReadBoolean();
        Visible = buffer.ReadBoolean();
        ShowIcon = buffer.ReadBoolean();
        Hidden = buffer.ReadOptional(_ => buffer.ReadPotionEffect());
    }

    public void Write(IByteBuffer buffer)
    {
        buffer.WriteVarInt(EffectId);
        buffer.WriteVarInt(Amplifier);
        buffer.WriteVarInt(Duration);
        buffer.WriteBoolean(Ambient);
        buffer.WriteBoolean(Visible);
        buffer.WriteBoolean(ShowIcon);
        buffer.WriteOptional(Hidden, hidden => { buffer.WritePotionEffect(hidden); });
    }
}
