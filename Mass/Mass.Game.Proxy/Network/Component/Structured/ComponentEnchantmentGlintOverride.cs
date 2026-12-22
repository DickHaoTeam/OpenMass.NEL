using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Network.Interface;

namespace Mass.Game.Proxy.Network.Component.Structured;

[Component(EnumProtocolVersion.V1206, 18)]
public class ComponentEnchantmentGlintOverride : IComponent, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public ComponentEnchantmentGlintOverride(EnumProtocolVersion version)
    {
    }

    public bool HasGlint { get; set; }

    public void Read(IByteBuffer buffer) => HasGlint = buffer.ReadBoolean();

    public void Write(IByteBuffer buffer) => buffer.WriteBoolean(HasGlint);
}
