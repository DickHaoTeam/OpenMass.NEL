using System.Collections.Generic;
using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Network.Interface;

namespace Mass.Game.Proxy.Network.Component.Structured;

[Component(EnumProtocolVersion.V1206, 33)]
public class ComponentWritableBookContent : IComponent, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public ComponentWritableBookContent(EnumProtocolVersion version)
    {
    }

    public List<Filterable<string>> FilteredContent { get; set; } = [];

    public void Read(IByteBuffer buffer) => FilteredContent =
        buffer.ReadPrefixedArray(_ => buffer.ReadFilterable(byteBuffer => buffer.ReadString()));

    public void Write(IByteBuffer buffer)
    {
        buffer.WritePrefixedArray(FilteredContent,
            list => { buffer.WriteFilterable(list, content => { buffer.WriteString(content); }); });
    }
}
