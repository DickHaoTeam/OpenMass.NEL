using System.Net;
using DotNetty.Buffers;
using Mass.Bedrock.Proxy.Network.Packet;
using Mass.Bedrock.Proxy.Network.RakNet.Protocol;

namespace Mass.Bedrock.Proxy.Packets.RakNet.Online;

[RakNetPacket(19)]
public class NewIncomingConnection : IRakNetPacket
{
    public IPEndPoint ServerAddress { get; set; } = new(IPAddress.Any, 0);

    public long RequestTimestamp { get; set; }

    public long AcceptedTimestamp { get; set; }

    public void Read(IByteBuffer buffer)
    {
        ServerAddress = buffer.ReadAddress();
        for (var i = 0; i < 10; i++)
        {
            buffer.ReadAddress();
        }
        RequestTimestamp = buffer.ReadLong();
        AcceptedTimestamp = buffer.ReadLong();
    }

    public void Write(IByteBuffer buffer)
    {
        buffer.WriteAddress(ServerAddress);
        var address = new IPEndPoint(IPAddress.Parse("0.0.0.0"), 0);
        for (var i = 0; i < 10; i++)
        {
            buffer.WriteAddress(address);
        }
        buffer.WriteLong(RequestTimestamp);
        buffer.WriteLong(AcceptedTimestamp);
    }
}
