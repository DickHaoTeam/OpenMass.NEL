using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;

namespace Mass.Game.Proxy.Network.Item;

public static class SlotCodec
{
    public static Slot? ReadSlot(this IByteBuffer buffer, EnumProtocolVersion version)
    {
        var slot = new Slot(version);
        slot.Read(buffer);
        if (slot.ItemCount == 0) return null;
        return slot;
    }

    public static void WriteSlot(this IByteBuffer buffer, Slot? slot, EnumProtocolVersion version)
    {
        if (slot == null)
            buffer.WriteVarInt(0);
        else
            slot.Write(buffer);
    }
}
