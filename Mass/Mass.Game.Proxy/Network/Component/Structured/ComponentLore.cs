using System.Collections.Generic;
using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Network.Interface;
using Mass.Game.Proxy.Network.Nbt;

namespace Mass.Game.Proxy.Network.Component.Structured;

[Component(EnumProtocolVersion.V1206, 7)]
public class ComponentLore(EnumProtocolVersion version)
    : IComponent, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public List<NbtTag?> Lines = [];

    public void Read(IByteBuffer buffer) => Lines = buffer.ReadPrefixedArray(_ => buffer.ReadNbtTag(version));

    public void Write(IByteBuffer buffer)
    {
        buffer.WritePrefixedArray(Lines, line => { buffer.WriteNbtTag(line, version); });
    }
}
