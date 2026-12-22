using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Network.Interface;
using Mass.Game.Proxy.Network.Nbt;

namespace Mass.Game.Proxy.Network.Component.Structured.Values;

public class Occupant(EnumProtocolVersion version) : IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public Occupant(EnumProtocolVersion version, NbtTag? entityData, int ticksInHive, int minTicksInHive)
        : this(version)
    {
        EntityData = entityData;
        TicksInHive = ticksInHive;
        MinTicksInHive = minTicksInHive;
    }

    public NbtTag? EntityData { get; set; }

    public int TicksInHive { get; set; }

    public int MinTicksInHive { get; set; }

    public void Read(IByteBuffer buffer)
    {
        EntityData = buffer.ReadNbtTag(version);
        TicksInHive = buffer.ReadVarInt();
        MinTicksInHive = buffer.ReadVarInt();
    }

    public void Write(IByteBuffer buffer)
    {
        buffer.WriteNbtTag(EntityData, version);
        buffer.WriteVarInt(TicksInHive);
        buffer.WriteVarInt(MinTicksInHive);
    }
}
