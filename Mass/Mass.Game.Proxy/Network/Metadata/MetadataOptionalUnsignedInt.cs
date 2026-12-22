using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Network.Interface;

namespace Mass.Game.Proxy.Network.Metadata;

[Metadata(EnumProtocolVersion.V1206, 20)]
public class MetadataOptionalUnsignedInt : IMetadata, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public MetadataOptionalUnsignedInt(EnumProtocolVersion version)
    {
    }

    public int? Value { get; set; }

    public void Read(IByteBuffer buffer)
    {
        var num = buffer.ReadVarInt();
        Value = num == 0 ? null : new int?(num - 1);
    }

    public void Write(IByteBuffer buffer) => buffer.WriteVarInt(Value.HasValue ? Value.Value + 1 : 0);
}
