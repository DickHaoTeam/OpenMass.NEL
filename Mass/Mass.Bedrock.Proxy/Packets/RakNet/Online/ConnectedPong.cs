using DotNetty.Buffers;
using Mass.Bedrock.Proxy.Network.Packet;

namespace Mass.Bedrock.Proxy.Packets.RakNet.Online;

[RakNetPacket(3)]
public class ConnectedPong : IRakNetPacket
{
    public long ClientTimestamp { get; set; }

    public long ServerTimestamp { get; set; }

    public void Read(IByteBuffer buffer)
    {
        ClientTimestamp = buffer.ReadLong();
        ServerTimestamp = buffer.ReadLong();
    }

    public void Write(IByteBuffer buffer)
    {
        buffer.WriteLong(ClientTimestamp);
        buffer.WriteLong(ServerTimestamp);
    }
}
