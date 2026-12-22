using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Network.Packet;
using Mass.Game.Proxy.Packets.Common;

namespace Mass.Game.Proxy.Packets.Configuration;

[PacketVersion(EnumProtocolVersion.V1206, 4)]
[PacketVersion(EnumProtocolVersion.V1211, 4)]
[PacketVersion(EnumProtocolVersion.V1218, 4)]
[PacketVersion(EnumProtocolVersion.V1219, 4)]
[PacketVersion(EnumProtocolVersion.V12111, 4)]
[Packet(EnumConnectionState.Configuration, EnumPacketDirection.Clientbound)]
public class ClientboundKeepAlivePacket(EnumProtocolVersion version) : KeepAlivePacket(version)
{
}
