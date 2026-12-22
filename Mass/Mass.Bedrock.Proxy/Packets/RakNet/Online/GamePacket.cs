using System;
using DotNetty.Buffers;
using Mass.Bedrock.Proxy.Network;
using Mass.Bedrock.Proxy.Network.Packet;

namespace Mass.Bedrock.Proxy.Packets.RakNet.Online;

[RakNetPacket(254)]
public class GamePacket : IRakNetPacket
{
    public byte[] Data { get; set; } = [];

    public void Read(IByteBuffer buffer)
    {
        Data = buffer.ReadAsBytes();
    }

    public void Write(IByteBuffer buffer)
    {
        buffer.WriteBytes(Data);
    }
}
