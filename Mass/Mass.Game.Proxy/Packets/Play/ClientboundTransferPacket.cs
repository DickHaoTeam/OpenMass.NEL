using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Network.Packet;
using Mass.Game.Proxy.Packets.Common;

namespace Mass.Game.Proxy.Packets.Play;

[PacketVersion(EnumProtocolVersion.V1206, 115)]
[Packet(EnumConnectionState.Play, EnumPacketDirection.Clientbound)]
[PacketVersion(EnumProtocolVersion.V12111, 127)]
[PacketVersion(EnumProtocolVersion.V1219, 127)]
[PacketVersion(EnumProtocolVersion.V1218, 122)]
[PacketVersion(EnumProtocolVersion.V1211, 115)]
public class ClientboundTransferPacket(EnumProtocolVersion version) : TransferPacket(version)
{
}
