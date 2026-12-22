using DotNetty.Buffers;
using Mass.Application.Event;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Minecraft;
using Mass.Game.Proxy.Minecraft.Events.Play;
using Mass.Game.Proxy.Network.Packet;
using Mass.Game.Proxy.Packets.Common;

namespace Mass.Game.Proxy.Packets.Configuration;

[PacketVersion(EnumProtocolVersion.V1206, 2)]
[PacketVersion(EnumProtocolVersion.V1211, 2)]
[PacketVersion(EnumProtocolVersion.V1218, 2)]
[PacketVersion(EnumProtocolVersion.V1219, 2)]
[PacketVersion(EnumProtocolVersion.V12111, 2)]
[Packet(EnumConnectionState.Configuration, EnumPacketDirection.Serverbound)]
public class ServerboundPluginMessagePacket(EnumProtocolVersion version) : PluginMessagePacket(version)
{
    public ServerboundPluginMessagePacket(EnumProtocolVersion version, string channel, IByteBuffer data)
        : this(version)
    {
        Channel = channel;
        Data = data;
    }

    public override bool Handle(Connection connection)
        => EventBus.Instance.CallBack(new EventClientPluginMessage(connection.Minecraft, this));
}
