using DotNetty.Buffers;
using Mass.Bedrock.Proxy.Network.Packet;
using Mass.Bedrock.Proxy.Network.RakNet.Protocol;

namespace Mass.Bedrock.Proxy.Packets.RakNet.Offline;

[RakNetPacket(1)]
public class UnconnectedPing : IRakNetPacket
{
    public long Time { get; set; }

    public long Guid { get; set; }

    public void Read(IByteBuffer buffer)
    {
        Time = buffer.ReadLong();
        buffer.ReadMagic();
        Guid = buffer.ReadLong();
    }

    public void Write(IByteBuffer buffer)
    {
        buffer.WriteLong(Time);
        buffer.WriteMagic();
        buffer.WriteLong(Guid);
    }
}
