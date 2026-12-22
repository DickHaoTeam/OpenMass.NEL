using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Network.Interface;

namespace Mass.Game.Proxy.Network.Component.Structured;

[Component(EnumProtocolVersion.V1206, 25)]
public class ComponentMapColor : IComponent, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public ComponentMapColor(EnumProtocolVersion version)
    {
    }

    public int RgbColor { get; set; }

    public void Read(IByteBuffer buffer) => RgbColor = buffer.ReadInt();

    public void Write(IByteBuffer buffer) => buffer.WriteInt(RgbColor);
}
