using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Network.Interface;

namespace Mass.Game.Proxy.Network.Component.Structured;

[Component(EnumProtocolVersion.V1206, 47)]
public class ComponentNoteBlockSound : IComponent, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public ComponentNoteBlockSound(EnumProtocolVersion version)
    {
    }

    public string SoundId { get; set; } = string.Empty;

    public void Read(IByteBuffer buffer) => SoundId = buffer.ReadString();

    public void Write(IByteBuffer buffer) => buffer.WriteString(SoundId);
}
