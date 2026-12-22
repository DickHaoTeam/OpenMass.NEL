using System;
using System.Security.Cryptography;

namespace Mass.Application.Desktop.Security;

public class Crc32 : HashAlgorithm
{
    private class SafeProxy
    {
        private readonly uint[] _table = new uint[4096];

        internal SafeProxy()
        {
            Init(3988292384u);
        }

        private void Init(uint poly)
        {
            for (var num = 0u; num < 256; num++)
            {
                var num2 = num;
                for (var i = 0; i < 16; i++)
                {
                    for (var j = 0; j < 8; j++)
                    {
                        num2 = (((num2 & 1) == 1) ? (poly ^ (num2 >> 1)) : (num2 >> 1));
                    }
                    _table[i * 256 + num] = num2;
                }
            }
        }

        public uint Append(uint crc, byte[] input, int offset, int length)
        {
            var num = 0xFFFFFFFFu ^ crc;
            while (length >= 16)
            {
                var num2 = _table[768 + input[offset + 12]] ^ _table[512 + input[offset + 13]] ^ _table[256 + input[offset + 14]] ^ _table[input[offset + 15]];
                var num3 = _table[1792 + input[offset + 8]] ^ _table[1536 + input[offset + 9]] ^ _table[1280 + input[offset + 10]] ^ _table[1024 + input[offset + 11]];
                var num4 = _table[2816 + input[offset + 4]] ^ _table[2560 + input[offset + 5]] ^ _table[2304 + input[offset + 6]] ^ _table[2048 + input[offset + 7]];
                num = _table[3840 + ((byte)num ^ input[offset])] ^ _table[3584 + ((byte)(num >> 8) ^ input[offset + 1])] ^ _table[3328 + ((byte)(num >> 16) ^ input[offset + 2])] ^ _table[3072 + ((num >> 24) ^ input[offset + 3])] ^ num4 ^ num3 ^ num2;
                offset += 16;
                length -= 16;
            }
            while (--length >= 0)
            {
                num = _table[(byte)(num ^ input[offset++])] ^ (num >> 8);
            }
            return num ^ 0xFFFFFFFFu;
        }
    }

    private uint _currentCrc;

    private readonly bool _isBigEndian;

    private static readonly SafeProxy _proxy = new();

    public Crc32(bool isBigEndian = false)
    {
        HashSizeValue = 32;
        _isBigEndian = isBigEndian;
    }

    private static uint Append(uint initial, byte[] input, int offset, int length)
    {
        if (input != null)
        {
            if (offset < 0 || length < 0 || offset + length > input.Length)
            {
                throw new ArgumentOutOfRangeException("length");
            }
            return AppendInternal(initial, input, offset, length);
        }
        throw new ArgumentNullException("input");
    }

    private static uint Append(uint initial, byte[] input)
    {
        if (input == null)
        {
            throw new ArgumentNullException();
        }
        return AppendInternal(initial, input, 0, input.Length);
    }

    public static uint Compute(byte[] input, int offset, int length)
 => Append(0u, input, offset, length);

    public static uint Compute(byte[] input)
 => Append(0u, input);

    public static uint ComputeAndWriteToEnd(byte[] input, int offset, int length)
    {
        if (length + 4 > input.Length)
        {
            throw new ArgumentOutOfRangeException("length", "Length of data should be less than array length - 4 bytes of CRC data");
        }
        var num = Append(0u, input, offset, length);
        var num2 = offset + length;
        input[num2] = (byte)num;
        input[num2 + 1] = (byte)(num >> 8);
        input[num2 + 2] = (byte)(num >> 16);
        input[num2 + 3] = (byte)(num >> 24);
        return num;
    }

    public static uint ComputeAndWriteToEnd(byte[] input)
    {
        if (input.Length < 4)
        {
            throw new ArgumentOutOfRangeException("input", "Input array should be 4 bytes at least");
        }
        return ComputeAndWriteToEnd(input, 0, input.Length - 4);
    }

    public static bool IsValidWithCrcAtEnd(byte[] input, int offset, int lengthWithCrc)
 => Append(0u, input, offset, lengthWithCrc) == 558161692;

    public static bool IsValidWithCrcAtEnd(byte[] input)
    {
        if (input.Length < 4)
        {
            throw new ArgumentOutOfRangeException("input", "Input array should be 4 bytes at least");
        }
        return Append(0u, input, 0, input.Length) == 558161692;
    }

    public override void Initialize()
    {
        _currentCrc = 0u;
    }

    protected override void HashCore(byte[] input, int offset, int length)
    {
        _currentCrc = AppendInternal(_currentCrc, input, offset, length);
    }

    protected override byte[] HashFinal()
    {
        if (_isBigEndian)
        {
            return
            [
                (byte)(_currentCrc >> 24),
                (byte)(_currentCrc >> 16),
                (byte)(_currentCrc >> 8),
                (byte)_currentCrc
            ];
        }
        return
        [
            (byte)_currentCrc,
            (byte)(_currentCrc >> 8),
            (byte)(_currentCrc >> 16),
            (byte)(_currentCrc >> 24)
        ];
    }

    private static uint AppendInternal(uint initial, byte[] input, int offset, int length)
    {
        if (length > 0)
        {
            return _proxy.Append(initial, input, offset, length);
        }
        return initial;
    }
}
