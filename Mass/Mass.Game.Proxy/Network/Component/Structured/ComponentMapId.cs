using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Network.Interface;

namespace Mass.Game.Proxy.Network.Component.Structured;

[Component(EnumProtocolVersion.V1206, 26)]
public class ComponentMapId : IComponent, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public ComponentMapId(EnumProtocolVersion version)
    {
    }

    public int MapId { get; set; }

    public void Read(IByteBuffer buffer) => MapId = buffer.ReadVarInt();

    public void Write(IByteBuffer buffer) => buffer.WriteVarInt(MapId);
}
