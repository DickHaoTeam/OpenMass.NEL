using System.Collections.Generic;
using DotNetty.Buffers;
using Mass.Bedrock.Proxy.Network;
using Mass.Bedrock.Proxy.Network.Packet;
using Mass.Bedrock.Proxy.Network.RakNet.Protocol;

namespace Mass.Bedrock.Proxy.Packets.RakNet.Online;

[RakNetPacket(128, 143)]
public class FrameSetPacket : IRakNetPacket
{
    public uint SequenceNumber { get; set; }

    public List<Frame> Frames { get; set; } = [];

    public void Read(IByteBuffer buffer)
    {
        SequenceNumber = buffer.ReadTriadLE();
        while (buffer.IsReadable())
        {
            Frames.Add(buffer.ReadFrame(SequenceNumber));
        }
    }

    public void Write(IByteBuffer buffer)
    {
        buffer.WriteTriadLE(SequenceNumber);
        foreach (Frame frame in Frames)
        {
            buffer.WriteFrame(frame);
        }
    }
}
