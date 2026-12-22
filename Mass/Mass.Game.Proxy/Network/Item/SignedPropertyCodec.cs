using DotNetty.Buffers;

namespace Mass.Game.Proxy.Network.Item;

public static class SignedPropertyCodec
{
    public static SignedProperty ReadSignedProperty(this IByteBuffer buffer)
    {
        SignedProperty signedProperty = new();
        signedProperty.Read(buffer);
        return signedProperty;
    }

    public static IByteBuffer WriteSignedProperty(this IByteBuffer buffer, SignedProperty property)
    {
        property.Write(buffer);
        return buffer;
    }
}
