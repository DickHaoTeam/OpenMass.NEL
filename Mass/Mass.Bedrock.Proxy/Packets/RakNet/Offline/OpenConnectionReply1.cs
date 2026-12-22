using DotNetty.Buffers;
using Mass.Bedrock.Proxy.Network.Packet;
using Mass.Bedrock.Proxy.Network.RakNet.Protocol;

namespace Mass.Bedrock.Proxy.Packets.RakNet.Offline;

[RakNetPacket(6)]
public class OpenConnectionReply1 : IRakNetPacket
{
    public long Guid { get; set; }

    public bool UseSecurity { get; set; }

    public uint Cookie { get; set; }

    public ushort MtuSize { get; set; }

    public void Read(IByteBuffer buffer)
    {
        buffer.ReadMagic();
        Guid = buffer.ReadLong();
        UseSecurity = buffer.ReadBoolean();
        if (UseSecurity)
        {
            Cookie = buffer.ReadUnsignedInt();
        }
        MtuSize = buffer.ReadUnsignedShort();
    }

    public void Write(IByteBuffer buffer)
    {
        buffer.WriteMagic();
        buffer.WriteLong(Guid);
        buffer.WriteBoolean(UseSecurity);
        if (UseSecurity)
        {
            buffer.WriteInt((int)Cookie);
        }
        buffer.WriteUnsignedShort(MtuSize);
    }
}
