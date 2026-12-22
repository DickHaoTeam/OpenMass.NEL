using System;
using System.Collections.Generic;
using System.Linq;
using Mass.Bedrock.Proxy.Network.RakNet.Protocol;

namespace Mass.Bedrock.Proxy.Network.RakNet.Queue;

public class Fragment(byte flags, uint compoundSize, uint orderedFrameIndex)
{
    public byte Flags { get; set; } = flags;

    public uint CompoundSize { get; set; } = compoundSize;

    public uint OrderedFrameIndex { get; set; } = orderedFrameIndex;

    public Dictionary<uint, Frame> Frames { get; set; } = [];

    public bool Full()
 => Frames.Count == CompoundSize;

    public void Insert(Frame frame)
    {
        if (!Full() && !Frames.ContainsKey(frame.FragmentIndex))
        {
            Frames[frame.FragmentIndex] = frame;
        }
    }

    public Frame Merge()
    {
        if (!Full())
        {
            throw new InvalidOperationException("Cannot merge fragments until the fragment is full.");
        }
        var list = Frames.Keys.ToList();
        list.Sort();
        var sequenceNumber = Frames[list.Last()].SequenceNumber;
        List<byte> list2 = [];
        foreach (var item in list)
        {
            list2.AddRange(Frames[item].Data);
        }
        Frame frame = new()
        {
            SequenceNumber = sequenceNumber,
            Flags = 0,
            LengthInBytes = (ushort)(list2.Count * 8),
            ReliableFrameIndex = 0u,
            SequencedFrameIndex = 0u,
            OrderedFrameIndex = OrderedFrameIndex,
            OrderChannel = 0,
            CompoundSize = 0u,
            CompoundId = 0,
            FragmentIndex = 0u,
            Data = [.. list2]
        };
        frame.Flags = (byte)(Flags & 0xE0);
        return frame;
    }
}
