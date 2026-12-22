using System.Collections.Generic;
using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Network.Interface;

namespace Mass.Game.Proxy.Network.Component.Structured;

[Component(EnumProtocolVersion.V1206, 23)]
public class ComponentStoredEnchantments : IComponent, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public ComponentStoredEnchantments(EnumProtocolVersion version)
    {
    }

    public Dictionary<int, int> Enchantments { get; set; } = [];

    public bool ShowInTooltip { get; set; }

    public void Read(IByteBuffer buffer)
    {
        Enchantments = buffer.ReadMap(_ => buffer.ReadVarInt(), _ => buffer.ReadVarInt());
        ShowInTooltip = buffer.ReadBoolean();
    }

    public void Write(IByteBuffer buffer)
    {
        buffer.WriteMap(Enchantments, id => { buffer.WriteVarInt(id); }, level => { buffer.WriteVarInt(level); });
        buffer.WriteBoolean(ShowInTooltip);
    }
}
