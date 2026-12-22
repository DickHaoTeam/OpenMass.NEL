using System.Collections.Generic;
using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Network.Interface;

namespace Mass.Game.Proxy.Network.Component.Structured;

[Component(EnumProtocolVersion.V1206, 34)]
public class ComponentWrittenBookContent(EnumProtocolVersion version)
    : IComponent, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public Filterable<string> Title { get; set; } = null!;

    public string Author { get; set; } = string.Empty;

    public int Generation { get; set; }

    public List<Filterable<IComponent>> Pages { get; set; } = [];

    public bool Resolved { get; set; }

    public void Read(IByteBuffer buffer)
    {
        Title = buffer.ReadFilterable(_ => buffer.ReadString());
        Author = buffer.ReadString();
        Generation = buffer.ReadVarInt();
        Pages = buffer.ReadPrefixedArray(_ => buffer.ReadFilterable(byteBuffer => buffer.ReadComponent(version)));
        Resolved = buffer.ReadBoolean();
    }

    public void Write(IByteBuffer buffer)
    {
        buffer.WriteFilterable(Title, content => { buffer.WriteString(content); });
        buffer.WriteString(Author);
        buffer.WriteVarInt(Generation);
        buffer.WritePrefixedArray(Pages,
            pages => { buffer.WriteFilterable(pages, page => { buffer.WriteComponent(page, version); }); });
        buffer.WriteBoolean(Resolved);
    }
}
