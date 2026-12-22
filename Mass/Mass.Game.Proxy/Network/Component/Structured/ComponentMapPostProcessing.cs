using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Network.Interface;

namespace Mass.Game.Proxy.Network.Component.Structured;

[Component(EnumProtocolVersion.V1206, 28)]
public class ComponentMapPostProcessing : IComponent, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public ComponentMapPostProcessing(EnumProtocolVersion version)
    {
    }

    public int Type { get; set; }

    public void Read(IByteBuffer buffer) => Type = buffer.ReadVarInt();

    public void Write(IByteBuffer buffer) => buffer.WriteVarInt(Type);
}
