using System.Net;
using System.Text.Json.Serialization;
using DotNetty.Buffers;
using Mass.Bedrock.Proxy.Network.Packet;
using Mass.Bedrock.Proxy.Network.RakNet.Protocol;

namespace Mass.Bedrock.Proxy.Packets.RakNet.Offline;

[RakNetPacket(8)]
public class OpenConnectionReply2 : IRakNetPacket
{
    public long Guid { get; set; }

    [JsonIgnore]
    public IPEndPoint Address { get; set; } = new(IPAddress.Any, 0);

    public ushort Mtu { get; set; }

    public bool EncryptionEnabled { get; set; }

    public void Read(IByteBuffer buffer)
    {
        buffer.ReadMagic();
        Guid = (byte)buffer.ReadLong();
        Address = buffer.ReadAddress();
        Mtu = buffer.ReadUnsignedShort();
        EncryptionEnabled = buffer.ReadBoolean();
    }

    public void Write(IByteBuffer buffer)
    {
        buffer.WriteMagic();
        buffer.WriteLong(Guid);
        buffer.WriteAddress(Address);
        buffer.WriteUnsignedShort(Mtu);
        buffer.WriteBoolean(EncryptionEnabled);
    }
}
