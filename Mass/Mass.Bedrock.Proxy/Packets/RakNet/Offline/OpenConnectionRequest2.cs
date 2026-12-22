using System.Net;
using System.Text.Json.Serialization;
using DotNetty.Buffers;
using Mass.Bedrock.Proxy.Network.Packet;
using Mass.Bedrock.Proxy.Network.RakNet.Protocol;

namespace Mass.Bedrock.Proxy.Packets.RakNet.Offline;

[RakNetPacket(7)]
public class OpenConnectionRequest2 : IRakNetPacket
{
    public bool HasChallenge { get; set; }

    public uint Cookie { get; set; }

    public bool UseSecurity { get; set; }

    [JsonIgnore]
    public IPEndPoint Address { get; set; } = new(IPAddress.Any, 0);

    public ushort Mtu { get; set; }

    public long Guid { get; set; }

    public void Read(IByteBuffer buffer)
    {
        buffer.ReadMagic();
        Address = buffer.ReadAddress();
        Mtu = buffer.ReadUnsignedShort();
        Guid = buffer.ReadLong();
    }

    public void Write(IByteBuffer buffer)
    {
        buffer.WriteMagic();
        if (UseSecurity)
        {
            buffer.WriteInt((int)Cookie);
            buffer.WriteBoolean(HasChallenge);
        }
        buffer.WriteAddress(Address);
        buffer.WriteUnsignedShort(Mtu);
        buffer.WriteLong(Guid);
    }
}
