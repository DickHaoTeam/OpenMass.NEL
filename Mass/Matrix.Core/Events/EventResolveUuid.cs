using System;
using Mass.Application.Event;

namespace Matrix.Core.Events;

public class EventResolveUuid(string name) : Event
{
    public string Name { get; } = name;

    public Guid Uuid { get; set; } = Guid.NewGuid();
}
