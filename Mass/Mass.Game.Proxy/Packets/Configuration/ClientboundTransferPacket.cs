using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Network.Packet;
using Mass.Game.Proxy.Packets.Common;

namespace Mass.Game.Proxy.Packets.Configuration;

[Packet(EnumConnectionState.Configuration, EnumPacketDirection.Clientbound)]
[PacketVersion(EnumProtocolVersion.V1206, 11)]
[PacketVersion(EnumProtocolVersion.V1219, 11)]
[PacketVersion(EnumProtocolVersion.V1218, 11)]
[PacketVersion(EnumProtocolVersion.V1211, 11)]
[PacketVersion(EnumProtocolVersion.V12111, 11)]
public class ClientboundTransferPacket(EnumProtocolVersion version) : TransferPacket(version)
{
}
