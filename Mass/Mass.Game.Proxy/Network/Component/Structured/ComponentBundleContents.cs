using System.Collections.Generic;
using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Network.Interface;
using Mass.Game.Proxy.Network.Item;

namespace Mass.Game.Proxy.Network.Component.Structured;

[Component(EnumProtocolVersion.V1206, 30)]
public class ComponentBundleContents(EnumProtocolVersion version)
    : IComponent, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public List<Slot?> Items { get; set; } = [];

    public void Read(IByteBuffer buffer) => Items = buffer.ReadPrefixedArray(_ => buffer.ReadSlot(version));

    public void Write(IByteBuffer buffer)
    {
        buffer.WritePrefixedArray(Items, item => { buffer.WriteSlot(item, version); });
    }
}
