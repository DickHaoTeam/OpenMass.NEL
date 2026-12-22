using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Minecraft;
using Mass.Game.Proxy.Network.Component.Chat;
using Mass.Game.Proxy.Network.Interface;
using Mass.Game.Proxy.Network.Packet;
using Mass.Game.Proxy.Network.Status;

namespace Mass.Game.Proxy.Packets.Status;

[PacketAllVersion(0)]
[Packet(EnumConnectionState.Status, EnumPacketDirection.Serverbound)]
public class ServerboundStatusRequestPacket(EnumProtocolVersion version)
    : IPacket, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public void Read(IByteBuffer buffer)
    {
    }

    public void Write(IByteBuffer buffer)
    {
    }

    public bool Handle(Connection connection)
    {
        var proxy = connection.Proxy;
        connection.SendPacket(EnumPacketDirection.Clientbound, new ClientboundStatusResponsePacket(version,
            new ServerStatus
            {
                Description = TextComponent.Create().Text("§o§e§lMass §f§lProxy\n")
                    .Text("§f" + (proxy.DisplayAddress ?? proxy.ServerAddress) + " §8│ §f" + proxy.Name)
                    .Build(),
                Players = new Players
                {
                    Max = 1,
                    Online = proxy.Connection != null ? 1 : 0,
                    Sample = []
                },
                Version = new Version
                {
                    Name = "Mass",
                    Protocol = (int)version
                }
            }.ToString()));
        return true;
    }
}
