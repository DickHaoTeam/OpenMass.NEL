using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Network.Interface;

namespace Mass.Game.Proxy.Network.Metadata;

[Metadata(EnumProtocolVersion.V1206, 19)]
public class MetadataVillagerData : IMetadata, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public MetadataVillagerData(EnumProtocolVersion version)
    {
    }

    public int Type { get; set; }

    public int Profession { get; set; }

    public int Level { get; set; }

    public void Read(IByteBuffer buffer)
    {
        Type = buffer.ReadVarInt();
        Profession = buffer.ReadVarInt();
        Level = buffer.ReadVarInt();
    }

    public void Write(IByteBuffer buffer)
    {
        buffer.WriteVarInt(Type);
        buffer.WriteVarInt(Profession);
        buffer.WriteVarInt(Level);
    }
}
