using DotNetty.Buffers;

namespace Mass.Game.Proxy.Network.Item;

public static class SignatureCodec
{
    public static Signature ReadSignature(this IByteBuffer buffer)
    {
        Signature signature = new();
        signature.Read(buffer);
        return signature;
    }

    public static IByteBuffer WriteSignature(this IByteBuffer buffer, Signature signature)
    {
        signature.Write(buffer);
        return buffer;
    }
}
