using System.Collections.Generic;
using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Network.Component.Structured.Values;
using Mass.Game.Proxy.Network.Interface;

namespace Mass.Game.Proxy.Network.Component.Structured;

[Component(EnumProtocolVersion.V1206, 31)]
public class ComponentPotionContents : IComponent, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public ComponentPotionContents(EnumProtocolVersion version)
    {
    }

    public Optional<int> PotionId { get; set; } = Optional<int>.Empty();

    public Optional<int> CustomColor { get; set; } = Optional<int>.Empty();

    public List<PotionEffect> CustomEffects { get; set; } = [];

    public void Read(IByteBuffer buffer)
    {
        PotionId = buffer.ReadOptional(_ => buffer.ReadVarInt());
        CustomColor = buffer.ReadOptional(_ => buffer.ReadInt());
        CustomEffects = buffer.ReadPrefixedArray(_ => buffer.ReadPotionEffect());
    }

    public void Write(IByteBuffer buffer)
    {
        buffer.WriteOptional(PotionId, potionId => { buffer.WriteVarInt(potionId); });
        buffer.WriteOptional(CustomColor, customColor => { buffer.WriteInt(customColor); });
        buffer.WritePrefixedArray(CustomEffects, effect => { buffer.WritePotionEffect(effect); });
    }
}
