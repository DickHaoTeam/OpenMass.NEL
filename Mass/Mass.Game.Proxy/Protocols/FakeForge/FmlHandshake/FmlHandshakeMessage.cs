using DotNetty.Buffers;

namespace Mass.Game.Proxy.Protocols.FakeForge.FmlHandshake;

public abstract class FmlHandshakeMessage
{
    public abstract void Read(IByteBuffer buffer);

    public abstract void Write(IByteBuffer buffer);
}
