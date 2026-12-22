using System;
using Mass.Game.Proxy.Enums;

namespace Mass.Game.Proxy.Network.Metadata;

[AttributeUsage(AttributeTargets.Class, AllowMultiple = true)]
public class MetadataAttribute(EnumProtocolVersion version, int id) : Attribute
{
    public EnumProtocolVersion Version { get; } = version;

    public int Id { get; } = id;
}
