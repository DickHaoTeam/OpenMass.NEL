using System;
using System.Collections.Concurrent;
using System.Linq;
using System.Reflection;
using DotNetty.Buffers;
using Mass.Common.Helpers;
using Mass.Game.Proxy.Enums;

namespace Mass.Game.Proxy.Network.Particle;

public static class ParticleManager
{
    private static readonly ConcurrentDictionary<EnumProtocolVersion, BiDictionary<int, Type>> Particles;

    static ParticleManager()
    {
        Particles = new ConcurrentDictionary<EnumProtocolVersion, BiDictionary<int, Type>>();
        foreach (var item in (from t in typeof(ParticleManager).Assembly.GetTypes()
                              where typeof(ParticleBase).IsAssignableFrom(t) && !t.IsAbstract
                              select t).ToList())
            foreach (var customAttribute in item.GetCustomAttributes<ParticleAttribute>())
            {
                var ids = customAttribute.Ids;
                foreach (var id in ids) RegisterParticle(customAttribute.Version, id, item);
            }
    }

    private static void RegisterParticle(EnumProtocolVersion version, int id, Type type)
    {
        if (!Particles.TryGetValue(version, out var value)) value = [];
        value[id] = type;
        Particles[version] = value;
    }

    private static ParticleBase GetParticle(EnumProtocolVersion version, int id)
    {
        if (Particles.TryGetValue(version, out var value) && value.TryGetValue(id, out var value2))
            return (ParticleBase)Activator.CreateInstance(value2, version, id)!;
        if (!Particles.TryGetValue(EnumProtocolVersion.All, out value) || !value.TryGetValue(id, out value2))
            throw new NotSupportedException($"Particle type {id} is not supported");
        return (ParticleBase)Activator.CreateInstance(value2, version, id)!;
    }

    public static ParticleBase ReadParticle(this IByteBuffer buffer, EnumProtocolVersion version)
    {
        var id = buffer.ReadVarInt();
        var particle = GetParticle(version, id);
        particle.Read(buffer);
        return particle;
    }

    public static IByteBuffer WriteParticle(this IByteBuffer buffer, ParticleBase particle, EnumProtocolVersion version)
    {
        buffer.WriteVarInt(particle.TypeId);
        particle.Write(buffer);
        return buffer;
    }
}
