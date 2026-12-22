using DotNetty.Buffers;
using Mass.Bedrock.Proxy.Network.Packet;
using Mass.Bedrock.Proxy.Network.RakNet.Protocol;

namespace Mass.Bedrock.Proxy.Packets.RakNet.Offline;

[RakNetPacket(28)]
public class UnconnectedPong : IRakNetPacket
{
    public long Time { get; set; }

    public long Guid { get; set; }

    public string? Motd { get; set; }

    public void Read(IByteBuffer buffer)
    {
        Time = buffer.ReadLong();
        Guid = buffer.ReadLong();
        buffer.ReadMagic();
        Motd = buffer.ReadRakNetString();
    }

    public void Write(IByteBuffer buffer)
    {
        buffer.WriteLong(Time);
        buffer.WriteLong(Guid);
        buffer.WriteMagic();
        buffer.WriteRakNetString(Motd);
    }
}
