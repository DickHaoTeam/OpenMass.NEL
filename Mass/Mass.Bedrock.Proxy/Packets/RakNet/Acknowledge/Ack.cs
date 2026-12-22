using System.Collections.Generic;
using DotNetty.Buffers;
using Mass.Bedrock.Proxy.Network.Packet;
using Mass.Bedrock.Proxy.Network.RakNet.Protocol;

namespace Mass.Bedrock.Proxy.Packets.RakNet.Acknowledge;

[RakNetPacket(192)]
public class Ack : IRakNetPacket
{
    public ushort RecordCount { get; set; }

    public List<AckRange> Sequences { get; set; } = [];

    public void Read(IByteBuffer buffer)
    {
        RecordCount = buffer.ReadUnsignedShort();
        Sequences = buffer.ReadSequences(RecordCount);
    }

    public void Write(IByteBuffer buffer)
    {
        buffer.WriteUnsignedShort((ushort)Sequences.Count);
        buffer.WriteSequences(Sequences);
    }
}
