using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Network.Packet;
using Mass.Game.Proxy.Packets.Common;

namespace Mass.Game.Proxy.Packets.Play;

[PacketVersion(EnumProtocolVersion.V1218, 38)]
[PacketVersion(EnumProtocolVersion.V1211, 38)]
[Packet(EnumConnectionState.Play, EnumPacketDirection.Clientbound)]
[PacketVersion(EnumProtocolVersion.V189, 0)]
[PacketVersion(EnumProtocolVersion.V12111, 43)]
[PacketVersion(EnumProtocolVersion.V1206, 38)]
[PacketVersion(EnumProtocolVersion.V1201, 35)]
[PacketVersion(EnumProtocolVersion.V1181, 33)]
[PacketVersion(EnumProtocolVersion.V1122, 31)]
[PacketVersion(EnumProtocolVersion.V1710, 0)]
public class ClientboundKeepAlivePacket(EnumProtocolVersion version) : KeepAlivePacket(version)
{
}
