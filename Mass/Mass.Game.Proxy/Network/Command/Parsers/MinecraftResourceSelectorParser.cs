using DotNetty.Buffers;
using Mass.Game.Proxy.Network.Interface;

namespace Mass.Game.Proxy.Network.Command.Parsers;

public class MinecraftResourceSelectorParser : IParser, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public string Registry { get; set; } = string.Empty;

    public void Read(IByteBuffer buffer) => Registry = buffer.ReadString();

    public void Write(IByteBuffer buffer) => buffer.WriteString(Registry);
}
