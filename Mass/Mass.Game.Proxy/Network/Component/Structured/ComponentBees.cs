using System.Collections.Generic;
using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Network.Component.Structured.Values;
using Mass.Game.Proxy.Network.Interface;

namespace Mass.Game.Proxy.Network.Component.Structured;

[Component(EnumProtocolVersion.V1206, 53)]
public class ComponentBees(EnumProtocolVersion version)
    : IComponent, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public List<Occupant> Bees { get; set; } = [];

    public void Read(IByteBuffer buffer) => Bees = buffer.ReadPrefixedArray(_ => buffer.ReadOccupant(version));

    public void Write(IByteBuffer buffer)
    {
        buffer.WritePrefixedArray(Bees, bee => { buffer.WriteOccupant(bee, version); });
    }
}
