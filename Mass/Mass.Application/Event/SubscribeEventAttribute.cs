using System;

namespace Mass.Application.Event;

[AttributeUsage(AttributeTargets.Method)]
public class SubscribeEventAttribute : Attribute
{
}
