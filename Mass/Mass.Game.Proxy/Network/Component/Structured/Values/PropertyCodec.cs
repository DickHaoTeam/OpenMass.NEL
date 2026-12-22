using DotNetty.Buffers;

namespace Mass.Game.Proxy.Network.Component.Structured.Values;

public static class PropertyCodec
{
    public static Property ReadProperty(this IByteBuffer buffer)
    {
        Property property = new();
        property.Read(buffer);
        return property;
    }

    public static IByteBuffer WriteProperty(this IByteBuffer buffer, Property property)
    {
        property.Write(buffer);
        return buffer;
    }
}
