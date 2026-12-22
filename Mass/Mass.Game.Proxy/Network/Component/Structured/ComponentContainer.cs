using System.Collections.Generic;
using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Network.Interface;
using Mass.Game.Proxy.Network.Item;

namespace Mass.Game.Proxy.Network.Component.Structured;

[Component(EnumProtocolVersion.V1206, 51)]
public class ComponentContainer(EnumProtocolVersion version)
    : IComponent, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public List<Slot?> Slots { get; set; } = [];

    public void Read(IByteBuffer buffer) => Slots = buffer.ReadPrefixedArray(_ => buffer.ReadSlot(version));

    public void Write(IByteBuffer buffer)
    {
        buffer.WritePrefixedArray(Slots, slot => { buffer.WriteSlot(slot, version); });
    }
}
