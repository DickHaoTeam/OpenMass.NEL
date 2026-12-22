using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Network.Packet;
using Mass.Game.Proxy.Packets.Common;

namespace Mass.Game.Proxy.Packets.Configuration;

[PacketVersion(EnumProtocolVersion.V1218, 0)]
[Packet(EnumConnectionState.Configuration, EnumPacketDirection.Clientbound)]
[PacketVersion(EnumProtocolVersion.V12111, 0)]
[PacketVersion(EnumProtocolVersion.V1211, 0)]
[PacketVersion(EnumProtocolVersion.V1206, 0)]
[PacketVersion(EnumProtocolVersion.V1219, 0)]
public class ClientboundCookieRequestPacket(EnumProtocolVersion version) : CookieRequestPacket(version)
{
}
