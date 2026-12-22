using DotNetty.Buffers;
using Mass.Application.Event;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Minecraft;
using Mass.Game.Proxy.Minecraft.Events;
using Mass.Game.Proxy.Network;
using Mass.Game.Proxy.Network.Component.Chat;
using Mass.Game.Proxy.Network.Interface;
using Mass.Game.Proxy.Network.Packet;

namespace Mass.Game.Proxy.Packets.Login;

[PacketAllVersion(0)]
[Packet(EnumConnectionState.Login, EnumPacketDirection.Clientbound)]
public class ClientboundDisconnectPacket : IPacket, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public ClientboundDisconnectPacket(EnumProtocolVersion version)
    {
    }

    public ClientboundDisconnectPacket(EnumProtocolVersion version, TextComponent text)
        : this(version)
    {
        Reason = text.ToString();
    }

    public string Reason { get; set; } = string.Empty;

    public void Read(IByteBuffer buffer) => Reason = buffer.ReadString();

    public void Write(IByteBuffer buffer) => buffer.WriteString(Reason);

    public bool Handle(Connection connection)
    {
        var eventDisconnect = new EventDisconnect(connection.Minecraft, EnumConnectionState.Login,
            TextComponent.FromJson(Reason));
        EventBus.Instance.CallBack(eventDisconnect);
        return false;
    }
}
