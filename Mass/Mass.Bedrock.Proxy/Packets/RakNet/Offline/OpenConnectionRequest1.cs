using DotNetty.Buffers;
using Mass.Bedrock.Proxy.Network.Packet;
using Mass.Bedrock.Proxy.Network.RakNet.Protocol;

namespace Mass.Bedrock.Proxy.Packets.RakNet.Offline;

[RakNetPacket(5)]
public class OpenConnectionRequest1 : IRakNetPacket
{
    public byte ProtocolVersion { get; set; }

    public ushort MtuSize { get; set; }

    public void Read(IByteBuffer buffer)
    {
        buffer.ReadMagic();
        ProtocolVersion = buffer.ReadByte();
        MtuSize = (ushort)(buffer.ReaderIndex + buffer.ReadableBytes + 28);
    }

    public void Write(IByteBuffer buffer)
    {
        buffer.WriteMagic();
        buffer.WriteByte(ProtocolVersion);
        buffer.WriteBytes(new byte[MtuSize - buffer.ReadableBytes - 28]);
    }
}
