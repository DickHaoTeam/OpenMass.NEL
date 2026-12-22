using System.Collections.Generic;
using DotNetty.Buffers;
using Mass.Game.Proxy.Network.Interface;

namespace Mass.Game.Proxy.Network.Component.Structured.Values;

public class FireworkExplosion : IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public FireworkExplosion()
    {
    }

    public FireworkExplosion(int shape, List<int> colors, List<int> fadeColors, bool hasTrail, bool hasTwinkle)
        : this()
    {
        Shape = shape;
        Colors = colors;
        FadeColors = fadeColors;
        HasTrail = hasTrail;
        HasTwinkle = hasTwinkle;
    }

    public int Shape { get; set; }

    public List<int> Colors { get; set; } = [];

    public List<int> FadeColors { get; set; } = [];

    public bool HasTrail { get; set; }

    public bool HasTwinkle { get; set; }

    public void Read(IByteBuffer buffer)
    {
        Shape = buffer.ReadVarInt();
        Colors = buffer.ReadPrefixedArray(_ => buffer.ReadInt());
        FadeColors = buffer.ReadPrefixedArray(_ => buffer.ReadInt());
        HasTrail = buffer.ReadBoolean();
        HasTwinkle = buffer.ReadBoolean();
    }

    public void Write(IByteBuffer buffer)
    {
        buffer.WriteVarInt(Shape);
        buffer.WritePrefixedArray(Colors, color => { buffer.WriteInt(color); });
        buffer.WritePrefixedArray(FadeColors, fadeColor => { buffer.WriteInt(fadeColor); });
        buffer.WriteBoolean(HasTrail);
        buffer.WriteBoolean(HasTwinkle);
    }
}
