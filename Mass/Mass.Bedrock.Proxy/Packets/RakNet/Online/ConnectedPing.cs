using DotNetty.Buffers;
using Mass.Bedrock.Proxy.Network.Packet;

namespace Mass.Bedrock.Proxy.Packets.RakNet.Online;

[RakNetPacket(0)]
public class ConnectedPing : IRakNetPacket
{
    public long ClientTimestamp { get; set; }

    public void Read(IByteBuffer buffer)
    {
        ClientTimestamp = buffer.ReadLong();
    }

    public void Write(IByteBuffer buffer)
    {
        buffer.WriteLong(ClientTimestamp);
    }
}
