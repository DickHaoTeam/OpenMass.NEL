using System;
using System.Collections.Generic;
using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Network.Interface;
using Mass.Game.Proxy.Network.Item;

namespace Mass.Game.Proxy.Network.Component.Structured;

[Component(EnumProtocolVersion.V1206, 46)]
public class ComponentProfile(EnumProtocolVersion version)
    : IComponent, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public Optional<string> Name { get; set; } = Optional<string>.Empty();

    public Optional<Guid> Uuid { get; set; } = Optional<Guid>.Empty();

    public List<SignedProperty> Properties { get; set; } = [];

    public void Read(IByteBuffer buffer)
    {
        Name = buffer.ReadOptional(_ => buffer.ReadString());
        Uuid = buffer.ReadOptional(_ => buffer.ReadUuid(version));
        Properties = buffer.ReadPrefixedArray(_ => buffer.ReadSignedProperty());
    }

    public void Write(IByteBuffer buffer)
    {
        buffer.WriteOptional(Name, name => { buffer.WriteString(name); });
        buffer.WriteOptional(Uuid, uuid => { buffer.WriteUuid(uuid, version); });
        buffer.WritePrefixedArray(Properties, property => { buffer.WriteSignedProperty(property); });
    }
}
