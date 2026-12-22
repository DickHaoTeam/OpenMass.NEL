using DotNetty.Buffers;
using Mass.Bedrock.Proxy.Network.Packet;

namespace Mass.Bedrock.Proxy.Packets.RakNet.Online;

[RakNetPacket(9)]
public class ConnectionRequest : IRakNetPacket
{
    public long Guid { get; set; }

    public long Time { get; set; }

    public bool UseEncryption { get; set; }

    public void Read(IByteBuffer buffer)
    {
        Guid = buffer.ReadLong();
        Time = buffer.ReadLong();
        UseEncryption = buffer.ReadBoolean();
    }

    public void Write(IByteBuffer buffer)
    {
        buffer.WriteLong(Guid);
        buffer.WriteLong(Time);
        buffer.WriteBoolean(UseEncryption);
    }
}
