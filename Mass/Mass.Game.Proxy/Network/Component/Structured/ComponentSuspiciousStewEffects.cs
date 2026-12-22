using System.Collections.Generic;
using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Network.Component.Structured.Values;
using Mass.Game.Proxy.Network.Interface;

namespace Mass.Game.Proxy.Network.Component.Structured;

[Component(EnumProtocolVersion.V1206, 32)]
public class ComponentSuspiciousStewEffects : IComponent, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public ComponentSuspiciousStewEffects(EnumProtocolVersion version)
    {
    }

    public List<SuspiciousStewEffectEntry> Effects { get; set; } = [];

    public void Read(IByteBuffer buffer) =>
        Effects = buffer.ReadPrefixedArray(_ => buffer.ReadSuspiciousStewEffectEntry());

    public void Write(IByteBuffer buffer)
    {
        buffer.WritePrefixedArray(Effects, entry => { buffer.WriteSuspiciousStewEffectEntry(entry); });
    }
}
