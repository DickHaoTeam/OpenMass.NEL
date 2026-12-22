using Mass.Application.Event;

namespace Mass.Game.Proxy.Minecraft.Events;

public class EventConnectServer(GameProxy proxy, string serverAddress, int port, bool transfer) : Event
{
    public GameProxy Proxy { get; } = proxy;

    public string ServerAddress { get; set; } = serverAddress;

    public int Port { get; set; } = port;

    public bool Transfer { get; set; } = transfer;
}
