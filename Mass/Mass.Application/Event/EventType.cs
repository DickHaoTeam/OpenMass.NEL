using System;
using System.Collections.Generic;

namespace Mass.Application.Event;

public static class EventType
{
    public static IEnumerable<Type> GetTypeHierarchy(Type? type)
    {
        while (type != null && typeof(Event).IsAssignableFrom(type))
        {
            yield return type;
            type = type.BaseType;
        }
    }
}
