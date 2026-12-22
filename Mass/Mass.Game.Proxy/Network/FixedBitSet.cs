using System;
using System.Linq;

namespace Mass.Game.Proxy.Network;

public class FixedBitSet
{
    private readonly byte[] _data;

    public FixedBitSet(int bitLength)
    {
        if (bitLength <= 0) throw new ArgumentOutOfRangeException("bitLength");
        Length = bitLength;
        _data = new byte[ByteLength];
    }

    public FixedBitSet(byte[] data, int bitLength)
    {
        if (bitLength > 0)
        {
            if (data == null) throw new ArgumentNullException("data");
            if (data.Length < FixedBitSetLength(bitLength))
                throw new ArgumentException("Data is shorter than required for given bit length.", "data");
            Length = bitLength;
            _data = [.. data.Take(ByteLength)];
            return;
        }

        throw new ArgumentOutOfRangeException("bitLength");
    }

    public int Length { get; }

    public int ByteLength => FixedBitSetLength(Length);

    public ReadOnlyMemory<byte> Data => _data;

    public bool this[int index]
    {
        get
        {
            if (index < 0 || index >= Length) throw new ArgumentOutOfRangeException("index");
            var num = index / 8;
            var num2 = index % 8;
            return (_data[num] & (1 << num2)) != 0;
        }
        set
        {
            if (index < 0 || index >= Length) throw new ArgumentOutOfRangeException("index");
            var num = index / 8;
            var num2 = index % 8;
            if (!value)
                _data[num] &= (byte)~(1 << num2);
            else
                _data[num] |= (byte)(1 << num2);
        }
    }

    public override string ToString()
        => string.Join("", Enumerable.Range(0, Length).Select(i => !this[i] ? "0" : "1"));

    public byte[] ToArray()
        => [.. _data];

    public static int FixedBitSetLength(int bitLength)
        => (bitLength + 7) / 8;
}
