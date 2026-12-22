using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Network.Packet;
using Mass.Game.Proxy.Packets.Common;

namespace Mass.Game.Proxy.Packets.Configuration;

[PacketVersion(EnumProtocolVersion.V1218, 1)]
[Packet(EnumConnectionState.Configuration, EnumPacketDirection.Serverbound)]
[PacketVersion(EnumProtocolVersion.V1219, 1)]
[PacketVersion(EnumProtocolVersion.V1211, 1)]
[PacketVersion(EnumProtocolVersion.V1206, 1)]
[PacketVersion(EnumProtocolVersion.V12111, 1)]
public class ServerboundCookieResponsePacket(EnumProtocolVersion version) : CookieResponsePacket(version)
{
}
