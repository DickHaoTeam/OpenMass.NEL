using System;
using Mass.Game.Proxy.Enums;

namespace Mass.Game.Proxy.Network.Component.Structured;

[AttributeUsage(AttributeTargets.Class, AllowMultiple = true)]
public class ComponentAttribute(EnumProtocolVersion version, int id) : Attribute
{
    public readonly int Id = id;
    public readonly EnumProtocolVersion Version = version;
}
