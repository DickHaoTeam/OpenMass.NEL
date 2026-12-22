using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Network.Interface;

namespace Mass.Game.Proxy.Network.Component.Structured;

[Component(EnumProtocolVersion.V1206, 1)]
public class ComponentMaxStackSize : IComponent, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public ComponentMaxStackSize(EnumProtocolVersion version)
    {
    }

    public int MaxStackSize { get; set; }

    public void Read(IByteBuffer buffer) => MaxStackSize = buffer.ReadVarInt();

    public void Write(IByteBuffer buffer) => buffer.WriteVarInt(MaxStackSize);
}
