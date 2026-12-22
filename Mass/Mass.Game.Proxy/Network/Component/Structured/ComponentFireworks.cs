using System.Collections.Generic;
using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Network.Component.Structured.Values;
using Mass.Game.Proxy.Network.Interface;

namespace Mass.Game.Proxy.Network.Component.Structured;

[Component(EnumProtocolVersion.V1206, 45)]
public class ComponentFireworks : IComponent, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public ComponentFireworks(EnumProtocolVersion version)
    {
    }

    public int FlightDuration { get; set; }

    public List<FireworkExplosion> Explosions { get; set; } = [];

    public void Read(IByteBuffer buffer)
    {
        FlightDuration = buffer.ReadVarInt();
        Explosions = buffer.ReadPrefixedArray(_ => buffer.ReadFireworkExplosion());
    }

    public void Write(IByteBuffer buffer)
    {
        buffer.WriteVarInt(FlightDuration);
        buffer.WritePrefixedArray(Explosions, explosion => { buffer.WriteFireworkExplosion(explosion); });
    }
}
