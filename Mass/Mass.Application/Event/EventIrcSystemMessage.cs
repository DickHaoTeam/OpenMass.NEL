namespace Mass.Application.Event;

public class EventIrcSystemMessage(string message) : Event
{
    public string Message { get; set; } = message;
}
