using System;
using System.Collections;
using System.Collections.Generic;

namespace Mass.Common.Helpers;

public class BiDictionary<TKey, TValue> : IEnumerable<KeyValuePair<TKey, TValue>>, IEnumerable
    where TKey : notnull
    where TValue : notnull
{
    private readonly Dictionary<TKey, TValue> _forward = [];

    private readonly Dictionary<TValue, TKey> _reverse = [];

    private BiDictionary(Dictionary<TKey, TValue> fwd, Dictionary<TValue, TKey> rev)
    {
        _forward = fwd;
        _reverse = rev;
    }

    public BiDictionary()
    {
    }

    public int Count => _forward.Count;

    public IEnumerable<TKey> Keys => _forward.Keys;

    public IEnumerable<TValue> Values => _forward.Values;

    public TValue this[TKey key]
    {
        get => _forward[key];
        set => Set(key, value);
    }

    public TKey this[TValue valueParam]
    {
        get => _reverse[valueParam];
        set => Set(value, valueParam);
    }

    public BiDictionary<TValue, TKey> InverseView => new(_reverse, _forward);

    public IEnumerator<KeyValuePair<TKey, TValue>> GetEnumerator()
        => _forward.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator()
        => GetEnumerator();

    public void Add(TKey key, TValue value)
    {
        if (_forward.ContainsKey(key)) throw new ArgumentException($"Key already exists: {key}");
        if (_reverse.ContainsKey(value)) throw new ArgumentException($"Value already exists: {value}");
        _forward.Add(key, value);
        _reverse.Add(value, key);
    }

    public bool TryAdd(TKey key, TValue value)
    {
        if (_forward.ContainsKey(key) || _reverse.ContainsKey(value)) return false;
        _forward.Add(key, value);
        _reverse.Add(value, key);
        return true;
    }

    public void Set(TKey key, TValue value)
    {
        if (_forward.TryGetValue(key, out var value2)) _reverse.Remove(value2);
        if (_reverse.TryGetValue(value, out var value3)) _forward.Remove(value3);
        _forward[key] = value;
        _reverse[value] = key;
    }

    public bool TryGetValue(TKey key, out TValue value)
        => _forward.TryGetValue(key, out value!);

    public bool TryGetKey(TValue value, out TKey key)
        => _reverse.TryGetValue(value, out key!);

    public TValue? GetValueOrDefault(TKey key, TValue? defaultValue = default)
    {
        if (!_forward.TryGetValue(key, out var value)) return defaultValue;
        return value;
    }

    public TKey? GetKeyOrDefault(TValue value, TKey? defaultKey = default)
    {
        if (!_reverse.TryGetValue(value, out var value2)) return defaultKey;
        return value2;
    }

    public bool ContainsKey(TKey key)
        => _forward.ContainsKey(key);

    public bool ContainsValue(TValue value)
        => _reverse.ContainsKey(value);

    public bool RemoveByKey(TKey key)
    {
        if (!_forward.TryGetValue(key, out var value)) return false;
        _forward.Remove(key);
        _reverse.Remove(value);
        return true;
    }

    public bool RemoveByValue(TValue value)
    {
        if (!_reverse.TryGetValue(value, out var value2)) return false;
        _reverse.Remove(value);
        _forward.Remove(value2);
        return true;
    }

    public void Clear()
    {
        _forward.Clear();
        _reverse.Clear();
    }
}
