using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Network.Interface;

namespace Mass.Game.Proxy.Network.Component.Structured;

[Component(EnumProtocolVersion.V1206, 35)]
public class ComponentTrim : IComponent, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public ComponentTrim(EnumProtocolVersion version)
    {
    }

    public int Material { get; set; }

    public int Pattern { get; set; }

    public bool ShowInTooltip { get; set; }

    public void Read(IByteBuffer buffer)
    {
        Material = buffer.ReadVarInt();
        Pattern = buffer.ReadVarInt();
        ShowInTooltip = buffer.ReadBoolean();
    }

    public void Write(IByteBuffer buffer)
    {
        buffer.WriteVarInt(Material);
        buffer.WriteVarInt(Pattern);
        buffer.WriteBoolean(ShowInTooltip);
    }
}
