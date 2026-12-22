using DotNetty.Buffers;

namespace Mass.Game.Proxy.Protocols.FakeForge.FmlHandshake.Messages;

public class HandshakeAck : FmlHandshakeMessage
{
    public HandshakeAck()
    {
    }

    public HandshakeAck(FmlHandshakeClientState phase)
    {
        Phase = (byte)phase;
    }

    public byte Phase { get; set; }

    public override void Read(IByteBuffer buffer) => Phase = buffer.ReadByte();

    public override void Write(IByteBuffer buffer) => buffer.WriteByte(Phase);
}
