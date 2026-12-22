using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;

namespace Mass.Game.Proxy.Network.Component.Structured.Values;

public static class AttributeModifierCodec
{
    public static AttributeModifier ReadAttributeModifier(this IByteBuffer buffer, EnumProtocolVersion version)
    {
        var attributeModifier = new AttributeModifier(version);
        attributeModifier.Read(buffer);
        return attributeModifier;
    }

    public static IByteBuffer WriteAttributeModifier(this IByteBuffer buffer, AttributeModifier attributeModifier,
        EnumProtocolVersion version)
    {
        attributeModifier.Write(buffer);
        return buffer;
    }
}
