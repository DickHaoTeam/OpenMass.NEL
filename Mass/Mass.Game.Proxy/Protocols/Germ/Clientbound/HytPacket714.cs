using DotNetty.Buffers;
using Mass.Game.Proxy.Network;

namespace Mass.Game.Proxy.Protocols.Germ.Clientbound;

public class HytPacket714 : GermPacket
{
    public string Message { get; set; } = string.Empty;

    public override void Read(IByteBuffer buffer) => Message = buffer.ReadString();

    public override void Write(IByteBuffer buffer) => buffer.WriteString(Message);
}
