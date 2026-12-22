using DotNetty.Buffers;
using Mass.Game.Proxy.Network;

namespace Mass.Game.Proxy.Protocols.EastLand;

public static class EastLandPacketCodec
{
    public static EastLandPacket ReadEastLandPacket(this IByteBuffer buffer)
    {
        buffer.ReadVarInt();
        var id = buffer.ReadShort();
        var length = buffer.ReadShort();
        var data = buffer.ReadAsBytes(length);
        return new EastLandPacket
        {
            Id = id,
            Data = data
        };
    }
}
