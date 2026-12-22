using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Network.Interface;

namespace Mass.Game.Proxy.Network.Component.Structured;

[Component(EnumProtocolVersion.V1206, 24)]
public class ComponentDyedColor : IComponent, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public ComponentDyedColor(EnumProtocolVersion version)
    {
    }

    public int RgbColor { get; set; }

    public bool ShowInTooltip { get; set; }

    public void Read(IByteBuffer buffer)
    {
        RgbColor = buffer.ReadInt();
        ShowInTooltip = buffer.ReadBoolean();
    }

    public void Write(IByteBuffer buffer)
    {
        buffer.WriteInt(RgbColor);
        buffer.WriteBoolean(ShowInTooltip);
    }
}
