using System.Linq;
using DotNetty.Buffers;

namespace Mass.Bedrock.Proxy.Network.RakNet.Protocol;

public static class FrameCodec
{
    public static Frame ReadFrame(this IByteBuffer buffer, uint sequenceNumber)
    {
        var frame = new Frame
        {
            SequenceNumber = sequenceNumber,
            Flags = buffer.ReadByte(),
            LengthInBytes = (ushort)(buffer.ReadUnsignedShort() / 8)
        };
        if (frame.IsReliable())
        {
            frame.ReliableFrameIndex = buffer.ReadTriadLE();
        }
        if (frame.IsSequenced())
        {
            frame.SequencedFrameIndex = buffer.ReadTriadLE();
        }
        if (frame.IsOrdered())
        {
            frame.OrderedFrameIndex = buffer.ReadTriadLE();
            frame.OrderChannel = buffer.ReadByte();
        }
        if ((frame.Flags & 0x10) != 0)
        {
            frame.CompoundSize = buffer.ReadUnsignedInt();
            frame.CompoundId = buffer.ReadUnsignedShort();
            frame.FragmentIndex = buffer.ReadUnsignedInt();
        }
        frame.Data = buffer.ReadAsBytes(frame.LengthInBytes);
        return frame;
    }

    public static void WriteFrame(this IByteBuffer buffer, Frame frame)
    {
        buffer.WriteByte(frame.Flags);
        buffer.WriteUnsignedShort((ushort)(frame.LengthInBytes * 8));
        if (frame.IsReliable())
        {
            buffer.WriteTriadLE(frame.ReliableFrameIndex);
        }
        if (frame.IsSequenced())
        {
            buffer.WriteTriadLE(frame.SequencedFrameIndex);
        }
        if (frame.IsOrdered())
        {
            buffer.WriteTriadLE(frame.OrderedFrameIndex);
            buffer.WriteByte(frame.OrderChannel);
        }
        if ((frame.Flags & 0x10) != 0)
        {
            buffer.WriteInt((int)frame.CompoundSize);
            buffer.WriteUnsignedShort(frame.CompoundId);
            buffer.WriteInt((int)frame.FragmentIndex);
        }
        buffer.WriteBytes([.. frame.Data]);
    }
}
