using System.Collections.Generic;
using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Network.Component.Structured.Values;
using Mass.Game.Proxy.Network.Interface;

namespace Mass.Game.Proxy.Network.Component.Structured;

[Component(EnumProtocolVersion.V1206, 10)]
public class ComponentCanPlaceOn(EnumProtocolVersion version)
    : IComponent, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public List<BlockPredicate> BlockPredicates { get; set; } = [];

    public bool ShowInTooltip { get; set; }

    public void Read(IByteBuffer buffer)
    {
        BlockPredicates = buffer.ReadPrefixedArray(_ => buffer.ReadBlockPredicate(version));
        ShowInTooltip = buffer.ReadBoolean();
    }

    public void Write(IByteBuffer buffer)
    {
        buffer.WritePrefixedArray(BlockPredicates, predicate => { buffer.WriteBlockPredicate(predicate, version); });
        buffer.WriteBoolean(ShowInTooltip);
    }
}
