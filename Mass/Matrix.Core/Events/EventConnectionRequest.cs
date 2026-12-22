using Mass.Application.Event;

namespace Matrix.Core.Events;

public class EventConnectionRequest(Connection connection, string playerName) : Event, IEventCancellable
{
    public Connection Connection { get; } = connection;

    public string PlayerName { get; } = playerName;

    public string Title { get; set; } = "§aMatrix 加载成功";

    public string SubTitle { get; set; } = string.Empty;

    public string FailedReason { get; set; } = "§e注入失败";
}
