using System.Collections.Generic;
using System.Linq;
using System.Net;
using Mass.Bedrock.Proxy.Network.RakNet.Protocol;

namespace Mass.Bedrock.Proxy.Network.RakNet.Queue;

public class ReceiveQueue
{
    private readonly object _fragmentQueueLock = new();

    private readonly object _orderedPacketsLock = new();

    private readonly object _packetsLock = new();

    private readonly object _sequenceAcksetLock = new();

    private readonly FragmentQueue _fragmentQueue = new();

    private uint _lastOrderedIndex;

    private readonly Dictionary<uint, Frame> _frameSetPackets = [];

    private readonly Dictionary<uint, Frame> _packets = [];

    private readonly AckSet _sequenceNumberAckset = new();

    private uint _sequencedFrameIndex;

    public void Insert(Frame frame)
    {
        lock (_packetsLock)
        {
            if (_packets.ContainsKey(frame.SequenceNumber))
            {
                return;
            }
        }
        lock (_sequenceAcksetLock)
        {
            _sequenceNumberAckset.Insert(frame.SequenceNumber);
        }
        switch (frame.GetReliability())
        {
            case Reliability.Reliable:
                lock (_packetsLock)
                {
                    _packets[frame.SequenceNumber] = frame;
                    break;
                }
            case Reliability.ReliableOrdered:
                if (frame.OrderedFrameIndex < _lastOrderedIndex)
                {
                    break;
                }
                if (!frame.IsFragment())
                {
                    lock (_orderedPacketsLock)
                    {
                        _frameSetPackets[frame.OrderedFrameIndex] = frame;
                        break;
                    }
                }
                lock (_fragmentQueueLock)
                {
                    _fragmentQueue.Insert(frame);
                }
                {
                    foreach (Frame item in _fragmentQueue.Flush())
                    {
                        lock (_orderedPacketsLock)
                        {
                            _frameSetPackets[item.OrderedFrameIndex] = item;
                        }
                    }
                    break;
                }
            case Reliability.ReliableSequenced:
                {
                    var sequencedFrameIndex = frame.SequencedFrameIndex;
                    if (sequencedFrameIndex >= _sequencedFrameIndex && !_packets.ContainsKey(frame.SequenceNumber))
                    {
                        lock (_packetsLock)
                        {
                            _packets[frame.SequenceNumber] = frame;
                        }
                        _sequencedFrameIndex = sequencedFrameIndex + 1;
                    }
                    break;
                }
            case Reliability.Unreliable:
                lock (_packetsLock)
                {
                    _packets[frame.SequenceNumber] = frame;
                    break;
                }
            case Reliability.UnreliableSequenced:
                {
                    var sequencedFrameIndex = frame.SequencedFrameIndex;
                    if (sequencedFrameIndex >= _sequencedFrameIndex && !_packets.ContainsKey(frame.SequenceNumber))
                    {
                        lock (_packetsLock)
                        {
                            _packets[frame.SequenceNumber] = frame;
                        }
                        _sequencedFrameIndex++;
                    }
                    break;
                }
        }
    }

    public List<AckRange> GetAck()
    {
        lock (_sequenceAcksetLock)
        {
            return _sequenceNumberAckset.GetAck();
        }
    }

    public List<AckRange> GetNack()
    {
        lock (_sequenceAcksetLock)
        {
            return _sequenceNumberAckset.GetNack();
        }
    }

    public List<Frame> Flush(IPEndPoint peerAddr)
    {
        List<Frame> list = [];
        lock (_orderedPacketsLock)
        {
            var list2 = _frameSetPackets.Keys.ToList();
            list2.Sort();
            foreach (var item3 in list2)
            {
                if (item3 == _lastOrderedIndex)
                {
                    Frame item = _frameSetPackets[item3];
                    list.Add(item);
                    _frameSetPackets.Remove(item3);
                    _lastOrderedIndex = item3 + 1;
                }
            }
        }
        lock (_packetsLock)
        {
            var list3 = _packets.Keys.ToList();
            list3.Sort();
            foreach (var item4 in list3)
            {
                Frame item2 = _packets[item4];
                list.Add(item2);
            }
            _packets.Clear();
            return list;
        }
    }

    public int GetOrderedPacketCount()
    {
        lock (_orderedPacketsLock)
        {
            return _frameSetPackets.Count;
        }
    }

    public int GetFragmentQueueSize()
    {
        lock (_fragmentQueueLock)
        {
            return _fragmentQueue.Size();
        }
    }

    public List<uint> GetOrderedKeys()
    {
        lock (_orderedPacketsLock)
        {
            return [.. _frameSetPackets.Keys];
        }
    }

    public int GetSize()
    {
        lock (_packetsLock)
        {
            return _packets.Count;
        }
    }
}
