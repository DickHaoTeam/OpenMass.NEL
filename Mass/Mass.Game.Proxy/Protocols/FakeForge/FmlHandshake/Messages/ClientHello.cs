using DotNetty.Buffers;

namespace Mass.Game.Proxy.Protocols.FakeForge.FmlHandshake.Messages;

public class ClientHello : FmlHandshakeMessage
{
    public byte FmlProtocolVersion { get; set; } = 2;

    public override void Read(IByteBuffer buffer) => FmlProtocolVersion = buffer.ReadByte();

    public override void Write(IByteBuffer buffer) => buffer.WriteByte(FmlProtocolVersion);
}
