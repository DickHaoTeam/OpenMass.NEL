using DotNetty.Buffers;

namespace Mass.Game.Proxy.Protocols.FakeForge.FmlHandshake.Messages;

public class ServerHello : FmlHandshakeMessage
{
    public byte FmlProtocolVersion { get; set; }

    public int OverrideDimension { get; set; }

    public override void Read(IByteBuffer buffer)
    {
        FmlProtocolVersion = buffer.ReadByte();
        if (FmlProtocolVersion > 1) OverrideDimension = buffer.ReadInt();
    }

    public override void Write(IByteBuffer buffer)
    {
        buffer.WriteByte(FmlProtocolVersion);
        if (FmlProtocolVersion > 1) buffer.WriteInt(OverrideDimension);
    }
}
