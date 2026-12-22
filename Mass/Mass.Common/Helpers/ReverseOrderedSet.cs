using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;

namespace Mass.Common.Helpers;

[JsonConverter(typeof(ReverseOrderedSetJsonConverterFactory))]
public class ReverseOrderedSet<T> : IEnumerable<T>, IEnumerable
{
    private readonly HashSet<T> _set = [];

    public ReverseOrderedSet()
    {
    }

    public ReverseOrderedSet(IEnumerable<T> collection, bool reverse = false)
    {
        IEnumerable<T> enumerable;
        if (!reverse)
            enumerable = collection;
        else
            enumerable = collection.Reverse();
        foreach (var item in enumerable) Add(item);
    }

    internal List<T> InternalList { get; } = [];

    public IEnumerator<T> GetEnumerator()
        => InternalList.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator()
        => InternalList.GetEnumerator();

    public void Add(T item)
    {
        if (_set.Add(item)) InternalList.Insert(0, item);
    }

    public bool Contains(T item)
        => _set.Contains(item);

    public void Clear()
    {
        _set.Clear();
        InternalList.Clear();
    }

    public void Remove(T item)
    {
        _set.Remove(item);
        InternalList.Remove(item);
    }
}
