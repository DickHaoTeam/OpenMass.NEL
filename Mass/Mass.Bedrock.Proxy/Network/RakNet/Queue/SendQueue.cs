using System.Collections.Generic;
using System.Linq;
using System.Net;
using Mass.Bedrock.Proxy.Network.Packet;
using Mass.Bedrock.Proxy.Network.RakNet.Exceptions;
using Mass.Bedrock.Proxy.Network.RakNet.Protocol;

namespace Mass.Bedrock.Proxy.Network.RakNet.Queue;

public class SendQueue(ushort mtu)
{
    private class SentPacketInfo(Frame packet, bool sent, long timestamp, int nackCount, List<uint> nackedSequenceNumbers)
    {
        public Frame Packet { get; } = packet;

        public bool Sent { get; set; } = sent;

        public long Timestamp { get; set; } = timestamp;

        public int NackCount { get; set; } = nackCount;

        public List<uint> NackedSequenceNumbers { get; } = nackedSequenceNumbers;
    }

    public const long DefaultTimeoutMills = 50L;

    private readonly object _packetsLock = new();

    private readonly object _sentPacketLock = new();

    private uint _ackSequenceNumber;

    private ushort _compoundId;

    private uint _orderedFrameIndex;

    private readonly List<Frame> _packets = [];

    private uint _reliableFrameIndex;

    private long _rto = 50L;

    private readonly List<SentPacketInfo> _sentPacket = [];

    private uint _sequenceNumber;

    private uint _sequencedFrameIndex;

    private long _srtt = 50L;

    public void Insert(Reliability reliability, IRakNetPacket packet)
    {
        Insert(reliability, IRakNetPacket.Write(packet));
    }

    public void Insert(Reliability reliability, byte[] buffer)
    {
        switch (reliability)
        {
            case Reliability.ReliableSequenced:
                {
                    if (buffer.Length > mtu - 60)
                    {
                        throw new RakNetException("Packet size exceed Mtu");
                    }
                    var frame2 = new Frame(reliability, buffer)
                    {
                        ReliableFrameIndex = _reliableFrameIndex,
                        SequencedFrameIndex = _sequencedFrameIndex,
                        OrderedFrameIndex = _orderedFrameIndex
                    };
                    lock (_packetsLock)
                    {
                        _packets.Add(frame2);
                    }
                    _reliableFrameIndex++;
                    _sequencedFrameIndex++;
                    break;
                }
            case Reliability.ReliableOrdered:
                {
                    if (buffer.Length < mtu - 60)
                    {
                        var frame3 = new Frame(reliability, buffer)
                        {
                            ReliableFrameIndex = _reliableFrameIndex,
                            OrderedFrameIndex = _orderedFrameIndex
                        };
                        lock (_packetsLock)
                        {
                            _packets.Add(frame3);
                        }
                        _reliableFrameIndex++;
                        _orderedFrameIndex++;
                        break;
                    }
                    var num = mtu - 60;
                    var num2 = buffer.Length / num;
                    if (buffer.Length % num != 0)
                    {
                        num2++;
                    }
                    for (var i = 0; i < num2; i++)
                    {
                        var num3 = num * i;
                        var num4 = ((i == num2 - 1) ? buffer.Length : (num * (i + 1)));
                        var frame4 = new Frame(reliability, [.. new List<byte>(buffer).GetRange(num3, num4 - num3)]);
                        frame4.Flags |= 16;
                        frame4.CompoundSize = (uint)num2;
                        frame4.CompoundId = _compoundId;
                        frame4.FragmentIndex = (uint)i;
                        frame4.ReliableFrameIndex = _reliableFrameIndex;
                        frame4.OrderedFrameIndex = _orderedFrameIndex;
                        lock (_packetsLock)
                        {
                            _packets.Add(frame4);
                        }
                        _reliableFrameIndex++;
                    }
                    _compoundId++;
                    _orderedFrameIndex++;
                    break;
                }
            case Reliability.UnreliableSequenced:
                {
                    if (buffer.Length > mtu - 60)
                    {
                        throw new RakNetException("Packet size exceed Mtu");
                    }
                    var frame5 = new Frame(reliability, buffer)
                    {
                        OrderedFrameIndex = _orderedFrameIndex,
                        SequencedFrameIndex = _sequencedFrameIndex
                    };
                    lock (_packetsLock)
                    {
                        _packets.Add(frame5);
                    }
                    _sequencedFrameIndex++;
                    break;
                }
            case Reliability.Unreliable:
                {
                    if (buffer.Length > mtu - 60)
                    {
                        throw new RakNetException("Packet size exceed Mtu");
                    }
                    var item = new Frame(reliability, buffer);
                    lock (_packetsLock)
                    {
                        _packets.Add(item);
                        break;
                    }
                }
            case Reliability.Reliable:
                {
                    if (buffer.Length > mtu - 60)
                    {
                        throw new RakNetException("Packet size exceed Mtu");
                    }
                    var frame = new Frame(reliability, buffer)
                    {
                        ReliableFrameIndex = _reliableFrameIndex
                    };
                    lock (_packetsLock)
                    {
                        _packets.Add(frame);
                    }
                    _reliableFrameIndex++;
                    break;
                }
        }
    }

    private void UpdateRto(long rtt)
    {
        _srtt = (long)(_srtt * 0.8 + rtt * 0.2);
        var num = (long)(1.5 * _srtt);
        num = ((num > 50) ? num : 50);
        _rto = ((num < 12000) ? num : 12000);
    }

    public long GetRto()
 => _rto;

    public void Nack(uint sequence, long tick)
    {
        for (var i = 0; i < _sentPacket.Count; i++)
        {
            SentPacketInfo sentPacketInfo = _sentPacket[i];
            if (sentPacketInfo.Sent && sentPacketInfo.Packet.SequenceNumber == sequence)
            {
                sentPacketInfo.Packet.SequenceNumber = _sequenceNumber;
                _sequenceNumber++;
                sentPacketInfo.Timestamp = tick;
                sentPacketInfo.NackCount++;
                sentPacketInfo.NackedSequenceNumbers.Add(sentPacketInfo.Packet.SequenceNumber);
            }
        }
    }

    public void Ack(uint sequence, long tick)
    {
        if (sequence != 0 && sequence != _ackSequenceNumber + 1)
        {
            for (var num = _ackSequenceNumber + 1; num < sequence; num++)
            {
                Nack(num, tick);
            }
        }
        _ackSequenceNumber = sequence;
        List<long> list = [];
        lock (_sentPacket)
        {
            for (var i = 0; i < _sentPacket.Count; i++)
            {
                SentPacketInfo sentPacketInfo = _sentPacket[i];
                if (sentPacketInfo.Packet.SequenceNumber == sequence || sentPacketInfo.NackedSequenceNumbers.Contains(sequence))
                {
                    list.Add(tick - sentPacketInfo.Timestamp);
                    lock (_sentPacketLock)
                    {
                        _sentPacket.RemoveAt(i);
                    }
                    break;
                }
            }
        }
        foreach (var item in list)
        {
            UpdateRto(item);
        }
    }

    private void Tick(long tick)
    {
        lock (_sentPacket)
        {
            for (var i = 0; i < _sentPacket.Count; i++)
            {
                SentPacketInfo sentPacketInfo = _sentPacket[i];
                var num = _rto;
                for (var j = 0; j < sentPacketInfo.NackCount; j++)
                {
                    num = (long)(num * 1.5);
                }
                if (sentPacketInfo.Sent && tick - sentPacketInfo.Timestamp >= num)
                {
                    sentPacketInfo.Packet.SequenceNumber = _sequenceNumber;
                    _sequenceNumber++;
                    sentPacketInfo.Sent = false;
                    sentPacketInfo.NackedSequenceNumbers.Add(sentPacketInfo.Packet.SequenceNumber);
                }
            }
        }
    }

    public List<Frame> Flush(long tick, IPEndPoint peerAddr)
    {
        Tick(tick);
        List<Frame> list = [];
        lock (_sentPacketLock)
        {
            if (_sentPacket.Count > 0)
            {
                _sentPacket.Where((SentPacketInfo item) => item.Packet != null).ToList().Sort((SentPacketInfo x, SentPacketInfo y) => x.Packet.SequenceNumber.CompareTo(y.Packet.SequenceNumber));
                for (var num = 0; num < _sentPacket.Count; num++)
                {
                    SentPacketInfo sentPacketInfo = _sentPacket[num];
                    if (!sentPacketInfo.Sent)
                    {
                        list.Add(sentPacketInfo.Packet);
                        sentPacketInfo.Sent = true;
                        sentPacketInfo.Timestamp = tick;
                        sentPacketInfo.NackCount++;
                    }
                }
                return list;
            }
        }
        lock (_packetsLock)
        {
            if (_packets.Count > 0)
            {
                foreach (Frame packet in _packets)
                {
                    lock (_sentPacketLock)
                    {
                        packet.SequenceNumber = _sequenceNumber;
                        _sequenceNumber++;
                        list.Add(packet);
                        if (packet.IsReliable())
                        {
                            _sentPacket.Add(new SentPacketInfo(packet, sent: true, tick, 0, [packet.SequenceNumber]));
                        }
                    }
                }
                _packets.Clear();
            }
        }
        return list;
    }

    public bool IsEmpty()
    {
        if (_packets.Count == 0)
        {
            return _sentPacket.Count == 0;
        }
        return false;
    }

    public int GetReliableQueueSize()
 => _packets.Count;

    public int GetSentQueueSize()
 => _sentPacket.Count;
}
