using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Network.Packet;
using Mass.Game.Proxy.Packets.Common;

namespace Mass.Game.Proxy.Packets.Play;

[PacketVersion(EnumProtocolVersion.V1122, 11)]
[PacketVersion(EnumProtocolVersion.V1181, 15)]
[PacketVersion(EnumProtocolVersion.V1201, 18)]
[PacketVersion(EnumProtocolVersion.V1206, 24)]
[PacketVersion(EnumProtocolVersion.V1211, 24)]
[PacketVersion(EnumProtocolVersion.V1218, 27)]
[Packet(EnumConnectionState.Play, EnumPacketDirection.Serverbound)]
[PacketVersion(EnumProtocolVersion.V189, 0)]
[PacketVersion(EnumProtocolVersion.V1710, 0)]
public class ServerboundKeepAlivePacket(EnumProtocolVersion version) : KeepAlivePacket(version)
{
}
