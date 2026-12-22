namespace Mass.Application.Event;

public class EventPayResult(string number) : Event
{
    public string OrderNumber { get; } = number;
}
