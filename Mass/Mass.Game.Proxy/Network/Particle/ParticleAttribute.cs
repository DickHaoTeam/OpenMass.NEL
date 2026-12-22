using System;
using Mass.Game.Proxy.Enums;

namespace Mass.Game.Proxy.Network.Particle;

[AttributeUsage(AttributeTargets.Class, AllowMultiple = true)]
public class ParticleAttribute(EnumProtocolVersion version, params int[] ids) : Attribute
{
    public EnumProtocolVersion Version { get; } = version;

    public int[] Ids { get; } = ids;
}
