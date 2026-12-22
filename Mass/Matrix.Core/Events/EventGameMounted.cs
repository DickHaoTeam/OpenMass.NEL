using Mass.Application.Event;
using Matrix.Core.Java;

namespace Matrix.Core.Events;

public class EventGameMounted(ShadowJavaGame game) : Event
{
    public ShadowJavaGame Game { get; } = game;
}
