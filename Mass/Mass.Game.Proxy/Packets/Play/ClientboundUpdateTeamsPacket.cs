using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Minecraft;
using Mass.Game.Proxy.Network.Interface;
using Mass.Game.Proxy.Network.Packet;
using Mass.Game.Proxy.Network.Team;

namespace Mass.Game.Proxy.Packets.Play;

[PacketVersion(EnumProtocolVersion.V1710, 62)]
[PacketVersion(EnumProtocolVersion.V189, 62)]
[PacketVersion(EnumProtocolVersion.V1201, 90)]
[PacketVersion(EnumProtocolVersion.V1122, 68)]
[PacketVersion(EnumProtocolVersion.V1181, 85)]
[PacketVersion(EnumProtocolVersion.V1211, 96)]
[PacketVersion(EnumProtocolVersion.V1206, 96)]
[Packet(EnumConnectionState.Play, EnumPacketDirection.Clientbound)]
public class ClientboundUpdateTeamsPacket(EnumProtocolVersion version)
    : IPacket, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public TeamActionBase Action { get; set; } = null!;

    public void Read(IByteBuffer buffer) => Action = buffer.ReadTeamAction(version);

    public void Write(IByteBuffer buffer) => buffer.WriteTeamAction(Action);

    public bool Handle(Connection connection)
        => false;
}
