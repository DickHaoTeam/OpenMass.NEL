using System.Collections.Generic;
using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Network.Interface;

namespace Mass.Game.Proxy.Network.Component.Structured;

[Component(EnumProtocolVersion.V1206, 50)]
public class ComponentPotDecorations : IComponent, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public ComponentPotDecorations(EnumProtocolVersion version)
    {
    }

    public List<int> ItemIds { get; set; } = [];

    public void Read(IByteBuffer buffer) => ItemIds = buffer.ReadPrefixedArray(_ => buffer.ReadVarInt());

    public void Write(IByteBuffer buffer)
    {
        buffer.WritePrefixedArray(ItemIds, i => { buffer.WriteVarInt(i); });
    }
}
