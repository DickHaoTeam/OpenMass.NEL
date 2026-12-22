using System.Collections.Generic;
using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Network.Component.Structured.Values;
using Mass.Game.Proxy.Network.Interface;

namespace Mass.Game.Proxy.Network.Component.Structured;

[Component(EnumProtocolVersion.V1206, 12)]
public class ComponentAttributeModifiers(EnumProtocolVersion version)
    : IComponent, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public List<AttributeModifier> AttributeModifiers { get; set; } = [];

    public bool ShowInTooltip { get; set; }

    public void Read(IByteBuffer buffer)
    {
        AttributeModifiers = buffer.ReadPrefixedArray(_ => buffer.ReadAttributeModifier(version));
        ShowInTooltip = buffer.ReadBoolean();
    }

    public void Write(IByteBuffer buffer)
    {
        buffer.WritePrefixedArray(AttributeModifiers,
            modifier => { buffer.WriteAttributeModifier(modifier, version); });
        buffer.WriteBoolean(ShowInTooltip);
    }
}
