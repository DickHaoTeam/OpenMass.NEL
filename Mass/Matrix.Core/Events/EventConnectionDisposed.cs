using Mass.Application.Event;

namespace Matrix.Core.Events;

public class EventConnectionDisposed(Connection connection, string playerName) : Event
{
    public Connection Connection { get; } = connection;

    public string PlayerName { get; } = playerName;
}
