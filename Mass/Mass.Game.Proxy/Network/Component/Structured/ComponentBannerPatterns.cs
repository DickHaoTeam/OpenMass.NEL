using System.Collections.Generic;
using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Network.Component.Structured.Values;
using Mass.Game.Proxy.Network.Interface;

namespace Mass.Game.Proxy.Network.Component.Structured;

[Component(EnumProtocolVersion.V1206, 48)]
public class ComponentBannerPatterns : IComponent, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public ComponentBannerPatterns(EnumProtocolVersion version)
    {
    }

    public List<Layer> Layers { get; set; } = [];

    public void Read(IByteBuffer buffer) => Layers = buffer.ReadPrefixedArray(_ => buffer.ReadLayer());

    public void Write(IByteBuffer buffer)
    {
        buffer.WritePrefixedArray(Layers, layer => { buffer.WriteLayer(layer); });
    }
}
