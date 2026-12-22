using System.Collections.Generic;
using Mass.Bedrock.Proxy.Network.RakNet.Protocol;

namespace Mass.Bedrock.Proxy.Network.RakNet.Queue;

public class AckSet
{
    private readonly List<AckRange> _ack = [];

    private readonly object _ackLock = new();

    private uint _lastMax;

    private readonly List<AckRange> _nack = [];

    private readonly object _nackLock = new();

    public void Insert(uint s)
    {
        if (s == 0)
        {
            return;
        }
        lock (_ackLock)
        {
            if (s > _lastMax && s != _lastMax + 1)
            {
                lock (_nackLock)
                {
                    _nack.Add(new AckRange(_lastMax + 1, s - 1));
                }
            }
            if (s > _lastMax)
            {
                _lastMax = s;
            }
        }
        lock (_ackLock)
        {
            if (_ack.Count > 0)
            {
                for (var i = 0; i < _ack.Count; i++)
                {
                    AckRange ackRange = _ack[i];
                    if (ackRange != null)
                    {
                        if (ackRange.Start != 0 && s == ackRange.Start - 1)
                        {
                            _ack.Insert(i, new AckRange(s, ackRange.End));
                            return;
                        }
                        if (s == ackRange.End + 1)
                        {
                            _ack.Insert(i, new AckRange(ackRange.Start, s));
                            return;
                        }
                    }
                }
            }
            _ack.Add(new AckRange(s, s));
        }
    }

    public List<AckRange> GetAck()
    {
        lock (_ackLock)
        {
            var result = new List<AckRange>(_ack);
            _ack.Clear();
            return result;
        }
    }

    public List<AckRange> GetNack()
    {
        lock (_nackLock)
        {
            var result = new List<AckRange>(_nack);
            _nack.Clear();
            return result;
        }
    }
}
