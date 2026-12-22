namespace Mass.Application.Event;

public class EventIrcMessage(string userName, string userRank, string message) : Event
{
    public string UserName { get; set; } = userName;

    public string UserRank { get; set; } = userRank;

    public string Message { get; set; } = message;
}
