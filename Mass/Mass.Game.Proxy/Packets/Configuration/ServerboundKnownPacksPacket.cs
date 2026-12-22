using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Network.Packet;
using Mass.Game.Proxy.Packets.Common;

namespace Mass.Game.Proxy.Packets.Configuration;

[Packet(EnumConnectionState.Configuration, EnumPacketDirection.Serverbound)]
[PacketVersion(EnumProtocolVersion.V12111, 7)]
[PacketVersion(EnumProtocolVersion.V1206, 7)]
[PacketVersion(EnumProtocolVersion.V1218, 7)]
[PacketVersion(EnumProtocolVersion.V1211, 7)]
[PacketVersion(EnumProtocolVersion.V1219, 7)]
public class ServerboundKnownPacksPacket : KnownPacksPacket
{
    public ServerboundKnownPacksPacket(EnumProtocolVersion version)
    {
    }
}
