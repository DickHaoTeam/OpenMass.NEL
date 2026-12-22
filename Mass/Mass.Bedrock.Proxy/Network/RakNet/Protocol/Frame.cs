namespace Mass.Bedrock.Proxy.Network.RakNet.Protocol;

public class Frame
{
    public ushort CompoundId;

    public uint CompoundSize;

    public byte[] Data = [];

    public byte Flags;

    public uint FragmentIndex;

    public ushort LengthInBytes;

    public byte OrderChannel;

    public uint OrderedFrameIndex;

    public uint ReliableFrameIndex;

    public uint SequenceNumber;

    public uint SequencedFrameIndex;

    public Frame()
    {
    }

    public Frame(Reliability r, byte[] data)
    {
        var flags = (byte)((uint)r << 5);
        Flags = flags;
        LengthInBytes = (ushort)data.Length;
        Data = data;
    }

    public bool IsFragment()
 => (Flags & 0x10) != 0;

    public bool IsReliable()
    {
        Reliability reliability = GetReliability();
        if (reliability != Reliability.Reliable && reliability != Reliability.ReliableOrdered)
        {
            return reliability == Reliability.ReliableSequenced;
        }
        return true;
    }

    public bool IsOrdered()
    {
        Reliability reliability = GetReliability();
        if (reliability != Reliability.UnreliableSequenced && reliability != Reliability.ReliableOrdered)
        {
            return reliability == Reliability.ReliableSequenced;
        }
        return true;
    }

    public bool IsSequenced()
    {
        Reliability reliability = GetReliability();
        if (reliability != Reliability.UnreliableSequenced)
        {
            return reliability == Reliability.ReliableSequenced;
        }
        return true;
    }

    public Reliability GetReliability()
 => (Reliability)((Flags & 0xE0) >> 5);
}
