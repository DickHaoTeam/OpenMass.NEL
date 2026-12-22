using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Network;

namespace Mass.Game.Proxy.Protocols.Germ.Clientbound;

public class GermWrappedPacket : GermPacket
{
    public bool Start { get; set; }

    public int FullLength { get; set; }

    public bool End { get; set; }

    public byte[] Data { get; set; } = [];

    public override void Read(IByteBuffer buffer)
    {
        Start = buffer.ReadBoolean();
        FullLength = buffer.ReadInt();
        End = buffer.ReadBoolean();
        Data = buffer.ReadAsBytes(EnumProtocolVersion.V1122);
    }

    public override void Write(IByteBuffer buffer)
    {
        buffer.WriteBoolean(Start);
        buffer.WriteInt(FullLength);
        buffer.WriteBoolean(End);
        buffer.WriteBytes(Data);
    }
}
