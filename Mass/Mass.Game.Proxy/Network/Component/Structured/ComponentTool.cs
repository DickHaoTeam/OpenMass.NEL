using System.Collections.Generic;
using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Network.Component.Structured.Values;
using Mass.Game.Proxy.Network.Interface;

namespace Mass.Game.Proxy.Network.Component.Structured;

[Component(EnumProtocolVersion.V1206, 22)]
public class ComponentTool : IComponent, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public ComponentTool(EnumProtocolVersion version)
    {
    }

    public List<Rule> Rules { get; set; } = [];

    public float DefaultMiningSpeed { get; set; }

    public int DamagePerBlock { get; set; }

    public void Read(IByteBuffer buffer)
    {
        Rules = buffer.ReadPrefixedArray(_ => buffer.ReadRule());
        DefaultMiningSpeed = buffer.ReadFloat();
        DamagePerBlock = buffer.ReadVarInt();
    }

    public void Write(IByteBuffer buffer)
    {
        buffer.WritePrefixedArray(Rules, rule => { buffer.WriteRule(rule); });
        buffer.WriteFloat(DefaultMiningSpeed);
        buffer.WriteVarInt(DamagePerBlock);
    }
}
