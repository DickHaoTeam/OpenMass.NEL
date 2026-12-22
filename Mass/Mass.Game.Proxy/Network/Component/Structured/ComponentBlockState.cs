using System.Collections.Generic;
using System.Linq;
using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Network.Interface;

namespace Mass.Game.Proxy.Network.Component.Structured;

[Component(EnumProtocolVersion.V1206, 52)]
public class ComponentBlockState : IComponent, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public ComponentBlockState(EnumProtocolVersion version)
    {
    }

    public Dictionary<string, string> Properties { get; set; } = [];

    public void Read(IByteBuffer buffer) => Properties = buffer
        .ReadPrefixedArray(_ => new KeyValuePair<string, string>(buffer.ReadString(), buffer.ReadString()))
        .ToDictionary();

    public void Write(IByteBuffer buffer)
    {
        buffer.WritePrefixedArray([.. Properties], property =>
        {
            buffer.WriteString(property.Key);
            buffer.WriteString(property.Value);
        });
    }
}
