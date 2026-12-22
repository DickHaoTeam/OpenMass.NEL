using System.Net;
using DotNetty.Buffers;
using Mass.Bedrock.Proxy.Network.Packet;
using Mass.Bedrock.Proxy.Network.RakNet.Protocol;

namespace Mass.Bedrock.Proxy.Packets.RakNet.Online;

[RakNetPacket(16)]
public class ConnectionRequestAccepted : IRakNetPacket
{
    public IPEndPoint ClientAddress { get; set; } = new(IPAddress.Any, 0);

    public ushort SystemIndex { get; set; }

    public long RequestTimestamp { get; set; }

    public long AcceptedTimestamp { get; set; }

    public void Read(IByteBuffer buffer)
    {
        ClientAddress = buffer.ReadAddress();
        SystemIndex = buffer.ReadUnsignedShort();
    }

    public void Write(IByteBuffer buffer)
    {
        buffer.WriteAddress(ClientAddress);
        buffer.WriteUnsignedShort(SystemIndex);
        for (var i = 0; i < 10; i++)
        {
            var address = new IPEndPoint(IPAddress.Parse("255.255.255.255"), 19132);
            buffer.WriteAddress(address);
        }
        buffer.WriteLong(RequestTimestamp);
        buffer.WriteLong(AcceptedTimestamp);
    }
}
