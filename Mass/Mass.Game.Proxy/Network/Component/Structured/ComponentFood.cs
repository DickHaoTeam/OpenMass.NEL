using System.Collections.Generic;
using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Network.Component.Structured.Values;
using Mass.Game.Proxy.Network.Interface;

namespace Mass.Game.Proxy.Network.Component.Structured;

[Component(EnumProtocolVersion.V1206, 20)]
public class ComponentFood : IComponent, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public ComponentFood(EnumProtocolVersion version)
    {
    }

    public int Nutrition { get; set; }

    public float SaturationModifier { get; set; }

    public bool CanAlwaysEat { get; set; }

    public float EatSeconds { get; set; }

    public List<PossibleEffect> PossibleEffects { get; set; } = [];

    public void Read(IByteBuffer buffer)
    {
        Nutrition = buffer.ReadVarInt();
        SaturationModifier = buffer.ReadFloat();
        CanAlwaysEat = buffer.ReadBoolean();
        EatSeconds = buffer.ReadFloat();
        PossibleEffects = buffer.ReadPrefixedArray(_ => buffer.ReadPossibleEffect());
    }

    public void Write(IByteBuffer buffer)
    {
        buffer.WriteVarInt(Nutrition);
        buffer.WriteFloat(SaturationModifier);
        buffer.WriteBoolean(CanAlwaysEat);
        buffer.WriteFloat(EatSeconds);
        buffer.WritePrefixedArray(PossibleEffects, effect => { buffer.WritePossibleEffect(effect); });
    }
}
