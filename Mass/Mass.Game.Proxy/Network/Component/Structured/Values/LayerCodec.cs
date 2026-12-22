using DotNetty.Buffers;

namespace Mass.Game.Proxy.Network.Component.Structured.Values;

public static class LayerCodec
{
    public static Layer ReadLayer(this IByteBuffer buffer)
    {
        Layer layer = new();
        layer.Read(buffer);
        return layer;
    }

    public static IByteBuffer WriteLayer(this IByteBuffer buffer, Layer layer)
    {
        layer.Write(buffer);
        return buffer;
    }
}
