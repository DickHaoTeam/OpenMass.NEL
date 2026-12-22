using System;
using System.Collections.Generic;
using System.Linq;

namespace Mass.Bedrock.Proxy.Network.Packet;

public class PacketPipeline
{
    private Dictionary<string, IPacketCodec> _codecs = [];

    public void AddLast(string name, IPacketCodec codec)
    {
        if (!_codecs.ContainsKey(name))
        {
            _codecs.TryAdd(name, codec);
        }
    }

    public void AddBefore(string beforeName, string name, IPacketCodec codec)
    {
        if (_codecs.ContainsKey(name))
        {
            throw new ArgumentException("Handler '" + name + "' already added in pipeline.");
        }
        if (!_codecs.ContainsKey(beforeName))
        {
            throw new ArgumentException("Handler '" + beforeName + "' not found in pipeline.");
        }
        Dictionary<string, IPacketCodec> dictionary = [];
        foreach (KeyValuePair<string, IPacketCodec> codec2 in _codecs)
        {
            if (codec2.Key == beforeName)
            {
                dictionary.TryAdd(name, codec);
            }
            dictionary.TryAdd(codec2.Key, codec2.Value);
        }
        _codecs = dictionary;
    }

    public void AddAfter(string afterName, string name, IPacketCodec codec)
    {
        if (_codecs.ContainsKey(name))
        {
            throw new ArgumentException("Handler '" + name + "' already added in pipeline.");
        }
        if (!_codecs.ContainsKey(afterName))
        {
            throw new ArgumentException("Handler '" + afterName + "' not found in pipeline.");
        }
        Dictionary<string, IPacketCodec> dictionary = [];
        foreach (KeyValuePair<string, IPacketCodec> codec2 in _codecs)
        {
            dictionary.TryAdd(codec2.Key, codec2.Value);
            if (codec2.Key == afterName)
            {
                dictionary.TryAdd(name, codec);
            }
        }
        _codecs = dictionary;
    }

    public byte[] ProcessBytes(byte[] bytes)
 => _codecs.Values.Aggregate(bytes, (byte[] current, IPacketCodec decoder) => decoder.ProcessBytes(current));
}
