using Mass.Application.Event;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Network.Component.Chat;
using Mass.Game.Proxy.Packets.Login;
using Matrix.Core.Events;

namespace Matrix.Core.Handlers;

public class LoginStartHandler : IPacketHandler<ServerboundLoginStartPacket>
{
    public bool Handle(Connection connection, ServerboundLoginStartPacket packet)
    {
        connection.PlayerName = packet.Name;
        var eventConnectionRequest = new EventConnectionRequest(connection, connection.PlayerName);
        if (!EventBus.Instance.CallBack(eventConnectionRequest))
        {
            connection.Title = eventConnectionRequest.Title;
            connection.SubTitle = eventConnectionRequest.SubTitle;
            var eventResolveUuid = new EventResolveUuid(packet.Name);
            EventBus.Instance.CallBack(eventResolveUuid);
            connection.SendPacket(EnumPacketDirection.Clientbound, new ClientboundLoginSuccessPacket(connection.Version)
            {
                Uuid = eventResolveUuid.Uuid,
                Name = packet.Name
            });
            return false;
        }

        connection.SendPacket(EnumPacketDirection.Clientbound, new ClientboundDisconnectPacket(connection.Version)
        {
            Reason = TextComponent.Create(eventConnectionRequest.FailedReason).ToString()
        });
        return false;
    }
}
