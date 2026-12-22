using System.Collections.Generic;
using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Network.Component.Structured;
using Mass.Game.Proxy.Network.Interface;

namespace Mass.Game.Proxy.Network.Item;

public class Slot(EnumProtocolVersion version) : IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public Slot(EnumProtocolVersion version, int itemCount, int itemId, List<IComponent> addComponents,
        List<int> removeComponents)
        : this(version)
    {
        ItemCount = itemCount;
        ItemId = itemId;
        AddComponents = addComponents;
        RemoveComponents = removeComponents;
    }

    public int ItemCount { get; set; }

    public int ItemId { get; set; }

    public List<IComponent> AddComponents { get; set; } = [];

    public List<int> RemoveComponents { get; set; } = [];

    public void Read(IByteBuffer buffer)
    {
        ItemCount = buffer.ReadVarInt();
        if (ItemCount != 0)
        {
            ItemId = buffer.ReadVarInt();
            var num = buffer.ReadVarInt();
            var num2 = buffer.ReadVarInt();
            for (var i = 0; i < num; i++) AddComponents.Add(buffer.ReadComponent(version));
            for (var j = 0; j < num2; j++) RemoveComponents.Add(buffer.ReadVarInt());
        }
    }

    public void Write(IByteBuffer buffer)
    {
        buffer.WriteVarInt(ItemCount);
        if (ItemCount == 0) return;
        buffer.WriteVarInt(ItemId);
        buffer.WriteVarInt(AddComponents.Count);
        buffer.WriteVarInt(RemoveComponents.Count);
        foreach (var addComponent in AddComponents) buffer.WriteComponent(addComponent, version);
        foreach (var removeComponent in RemoveComponents) buffer.WriteVarInt(removeComponent);
    }
}
