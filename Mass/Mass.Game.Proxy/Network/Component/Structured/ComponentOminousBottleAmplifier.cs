using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Network.Interface;

namespace Mass.Game.Proxy.Network.Component.Structured;

[Component(EnumProtocolVersion.V1206, 41)]
public class ComponentOminousBottleAmplifier : IComponent, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public ComponentOminousBottleAmplifier(EnumProtocolVersion version)
    {
    }

    public int Amplifier { get; set; }

    public void Read(IByteBuffer buffer) => Amplifier = buffer.ReadVarInt();

    public void Write(IByteBuffer buffer) => buffer.WriteVarInt(Amplifier);
}
