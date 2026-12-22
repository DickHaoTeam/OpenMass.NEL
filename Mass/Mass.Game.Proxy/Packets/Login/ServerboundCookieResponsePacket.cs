using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Network.Packet;
using Mass.Game.Proxy.Packets.Common;

namespace Mass.Game.Proxy.Packets.Login;

[PacketVersion(EnumProtocolVersion.V1206, 4)]
[PacketVersion(EnumProtocolVersion.V1211, 4)]
[PacketVersion(EnumProtocolVersion.V1218, 4)]
[Packet(EnumConnectionState.Login, EnumPacketDirection.Serverbound)]
[PacketVersion(EnumProtocolVersion.V12111, 4)]
[PacketVersion(EnumProtocolVersion.V1219, 4)]
public class ServerboundCookieResponsePacket(EnumProtocolVersion version) : CookieResponsePacket(version)
{
}
