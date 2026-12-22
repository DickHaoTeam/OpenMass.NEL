using DotNetty.Buffers;
using Mass.Bedrock.Proxy.Network.Packet;
using Mass.Bedrock.Proxy.Network.RakNet.Protocol;

namespace Mass.Bedrock.Proxy.Packets.RakNet.Offline;

[RakNetPacket(18)]
public class AlreadyConnected : IRakNetPacket
{
    public long Guid { get; set; }

    public void Read(IByteBuffer buffer)
    {
        buffer.ReadMagic();
        Guid = buffer.ReadLong();
    }

    public void Write(IByteBuffer buffer)
    {
        buffer.WriteMagic();
        buffer.WriteLong(Guid);
    }
}
