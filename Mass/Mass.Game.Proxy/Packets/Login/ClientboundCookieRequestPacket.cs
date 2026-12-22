using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Network.Packet;
using Mass.Game.Proxy.Packets.Common;

namespace Mass.Game.Proxy.Packets.Login;

[PacketVersion(EnumProtocolVersion.V1206, 5)]
[PacketVersion(EnumProtocolVersion.V1219, 5)]
[Packet(EnumConnectionState.Login, EnumPacketDirection.Clientbound)]
[PacketVersion(EnumProtocolVersion.V12111, 5)]
[PacketVersion(EnumProtocolVersion.V1211, 5)]
[PacketVersion(EnumProtocolVersion.V1218, 5)]
public class ClientboundCookieRequestPacket(EnumProtocolVersion version) : CookieRequestPacket(version)
{
}
