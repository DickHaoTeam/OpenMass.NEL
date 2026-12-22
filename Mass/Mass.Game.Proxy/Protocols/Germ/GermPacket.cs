using DotNetty.Buffers;

namespace Mass.Game.Proxy.Protocols.Germ;

public abstract class GermPacket
{
    public abstract void Read(IByteBuffer buffer);

    public abstract void Write(IByteBuffer buffer);
}
