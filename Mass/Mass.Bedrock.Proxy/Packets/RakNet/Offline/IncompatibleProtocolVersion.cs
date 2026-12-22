using DotNetty.Buffers;
using Mass.Bedrock.Proxy.Network.Packet;
using Mass.Bedrock.Proxy.Network.RakNet.Protocol;

namespace Mass.Bedrock.Proxy.Packets.RakNet.Offline;

[RakNetPacket(25)]
public class IncompatibleProtocolVersion : IRakNetPacket
{
    public byte ServerProtocol { get; set; }

    public long ServerGuid { get; set; }

    public void Read(IByteBuffer buffer)
    {
        ServerProtocol = buffer.ReadByte();
        buffer.ReadMagic();
        ServerGuid = buffer.ReadLong();
    }

    public void Write(IByteBuffer buffer)
    {
        buffer.WriteByte(ServerProtocol);
        buffer.WriteMagic();
        buffer.WriteLong(ServerGuid);
    }
}
