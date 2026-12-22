using System;
using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Network.Interface;

namespace Mass.Game.Proxy.Network.Component.Structured.Values;

public class AttributeModifier(EnumProtocolVersion version) : IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public AttributeModifier(EnumProtocolVersion version, int attributeId, string name, double value, int operation,
        int slot)
        : this(version)
    {
        AttributeId = attributeId;
        Name = name;
        Value = value;
        Operation = operation;
        Slot = slot;
    }

    public int AttributeId { get; set; }

    public Guid Uuid { get; set; }

    public string Name { get; set; } = string.Empty;

    public double Value { get; set; }

    public int Operation { get; set; }

    public int Slot { get; set; }

    public void Read(IByteBuffer buffer)
    {
        AttributeId = buffer.ReadVarInt();
        Uuid = buffer.ReadUuid(version);
        Name = buffer.ReadString();
        Value = buffer.ReadDouble();
        Operation = buffer.ReadVarInt();
        Slot = buffer.ReadVarInt();
    }

    public void Write(IByteBuffer buffer)
    {
        buffer.WriteVarInt(AttributeId);
        buffer.WriteUuid(Uuid, version);
        buffer.WriteString(Name);
        buffer.WriteDouble(Value);
        buffer.WriteVarInt(Operation);
        buffer.WriteVarInt(Slot);
    }
}
