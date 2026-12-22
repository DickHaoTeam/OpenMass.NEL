using System.Collections.Generic;
using System.Linq;
using Mass.Bedrock.Proxy.Network.RakNet.Protocol;

namespace Mass.Bedrock.Proxy.Network.RakNet.Queue;

public class FragmentQueue
{
    private readonly Dictionary<ushort, Fragment> _fragments = [];

    public void Insert(Frame frame)
    {
        lock (_fragments)
        {
            if (_fragments.ContainsKey(frame.CompoundId))
            {
                _fragments[frame.CompoundId].Insert(frame);
                return;
            }
            var fragment = new Fragment(frame.Flags, frame.CompoundSize, frame.OrderedFrameIndex);
            var compoundId = frame.CompoundId;
            fragment.Insert(frame);
            _fragments[compoundId] = fragment;
        }
    }

    public List<Frame> Flush()
    {
        List<Frame> list = [];
        var list2 = _fragments.Keys.ToList();
        lock (_fragments)
        {
            foreach (var item in list2)
            {
                Fragment fragment = _fragments[item];
                if (fragment.Full())
                {
                    list.Add(fragment.Merge());
                    _fragments.Remove(item);
                }
            }
            return list;
        }
    }

    public int Size()
 => _fragments.Count;
}
