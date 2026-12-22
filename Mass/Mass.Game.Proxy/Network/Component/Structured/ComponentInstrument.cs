using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Network.Interface;

namespace Mass.Game.Proxy.Network.Component.Structured;

[Component(EnumProtocolVersion.V1206, 40)]
public class ComponentInstrument : IComponent, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public ComponentInstrument(EnumProtocolVersion version)
    {
    }

    public int Instrument { get; set; }

    public void Read(IByteBuffer buffer) => Instrument = buffer.ReadVarInt();

    public void Write(IByteBuffer buffer) => buffer.WriteVarInt(Instrument);
}
