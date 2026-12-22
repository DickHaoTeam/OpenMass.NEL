using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Network.Interface;
using Mass.Game.Proxy.Network.Nbt;

namespace Mass.Game.Proxy.Network.Item;

public class BlockEntity(EnumProtocolVersion version) : IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public byte PackedXZ { get; set; }

    public short Y { get; set; }

    public int Type { get; set; }

    public NbtTag? Data { get; set; }

    public void Read(IByteBuffer buffer)
    {
        PackedXZ = buffer.ReadByte();
        Y = buffer.ReadShort();
        Type = buffer.ReadVarInt();
        Data = buffer.ReadNbtTag(version);
    }

    public void Write(IByteBuffer buffer)
    {
        buffer.WriteByte(PackedXZ);
        buffer.WriteShort(Y);
        buffer.WriteVarInt(Type);
        buffer.WriteNbtTag(Data, version);
    }
}
