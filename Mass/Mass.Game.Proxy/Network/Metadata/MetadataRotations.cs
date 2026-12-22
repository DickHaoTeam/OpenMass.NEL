using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Network.Interface;

namespace Mass.Game.Proxy.Network.Metadata;

[Metadata(EnumProtocolVersion.V1206, 9)]
public class MetadataRotations : IMetadata, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public MetadataRotations(EnumProtocolVersion version)
    {
    }

    public float X { get; set; }

    public float Y { get; set; }

    public float Z { get; set; }

    public void Read(IByteBuffer buffer)
    {
        X = buffer.ReadFloat();
        Y = buffer.ReadFloat();
        Z = buffer.ReadFloat();
    }

    public void Write(IByteBuffer buffer)
    {
        buffer.WriteFloat(X);
        buffer.WriteFloat(Y);
        buffer.WriteFloat(Z);
    }
}
