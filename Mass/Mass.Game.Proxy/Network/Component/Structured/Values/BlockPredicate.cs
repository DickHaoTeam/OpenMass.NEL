using System.Collections.Generic;
using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Network.Interface;
using Mass.Game.Proxy.Network.Nbt;

namespace Mass.Game.Proxy.Network.Component.Structured.Values;

public class BlockPredicate(EnumProtocolVersion version) : IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public BlockPredicate(EnumProtocolVersion version, Optional<IdSet> blocks, Optional<List<Property>> properties,
        Optional<NbtTag?> nbt, List<IComponent> dataComponents, Dictionary<int, NbtTag?> partialDataComponentPredicates)
        : this(version)
    {
        Blocks = blocks;
        Properties = properties;
        Nbt = nbt;
        DataComponents = dataComponents;
        PartialDataComponentPredicates = partialDataComponentPredicates;
    }

    public Optional<IdSet> Blocks { get; set; } = Optional<IdSet>.Empty();

    public Optional<List<Property>> Properties { get; set; } = Optional<List<Property>>.Empty();

    public Optional<NbtTag?> Nbt { get; set; } = Optional<NbtTag?>.Empty();

    public List<IComponent> DataComponents { get; set; } = [];

    public Dictionary<int, NbtTag?> PartialDataComponentPredicates { get; set; } = [];

    public void Read(IByteBuffer buffer)
    {
        Blocks = buffer.ReadOptional(_ => buffer.ReadIdSet());
        Properties = buffer.ReadOptional(_ => buffer.ReadPrefixedArray(byteBuffer => buffer.ReadProperty()));
        Nbt = buffer.ReadOptional(_ => buffer.ReadNbtTag(version));
        DataComponents = buffer.ReadPrefixedArray(_ => buffer.ReadComponent(version));
        PartialDataComponentPredicates = buffer.ReadMap(_ => buffer.ReadVarInt(), _ => buffer.ReadNbtTag(version));
    }

    public void Write(IByteBuffer buffer)
    {
        buffer.WriteOptional(Blocks, blocks => { buffer.WriteIdSet(blocks); });
        buffer.WriteOptional(Properties,
            properties => { buffer.WritePrefixedArray(properties, property => { buffer.WriteProperty(property); }); });
        buffer.WriteOptional(Nbt, nbt => { buffer.WriteNbtTag(nbt, version); });
        buffer.WritePrefixedArray(DataComponents, dataComponent => { buffer.WriteComponent(dataComponent, version); });
        buffer.WriteMap(PartialDataComponentPredicates, key => { buffer.WriteVarInt(key); },
            tag => { buffer.WriteNbtTag(tag, version); });
    }
}
