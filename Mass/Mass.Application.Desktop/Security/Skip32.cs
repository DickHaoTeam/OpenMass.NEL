using System;
using System.Globalization;

namespace Mass.Application.Desktop.Security;

public class Skip32
{
    public const int KeySize = 10;

    public const int BlockSize = 4;

    private byte[] _key;

    private static readonly byte[] _ftable =
    [
        163, 215, 9, 131, 248, 72, 246, 244, 179, 33,
        21, 120, 153, 177, 175, 249, 231, 45, 77, 138,
        206, 76, 202, 46, 82, 149, 217, 30, 78, 56,
        68, 40, 10, 223, 2, 160, 23, 241, 96, 104,
        18, 183, 122, 195, 233, 250, 61, 83, 150, 132,
        107, 186, 242, 99, 154, 25, 124, 174, 229, 245,
        247, 22, 106, 162, 57, 182, 123, 15, 193, 147,
        129, 27, 238, 180, 26, 234, 208, 145, 47, 184,
        85, 185, 218, 133, 63, 65, 191, 224, 90, 88,
        128, 95, 102, 11, 216, 144, 53, 213, 192, 167,
        51, 6, 101, 105, 69, 0, 148, 86, 109, 152,
        155, 118, 151, 252, 178, 194, 176, 254, 219, 32,
        225, 235, 214, 228, 221, 71, 74, 29, 66, 237,
        158, 110, 73, 60, 205, 67, 39, 210, 7, 212,
        222, 199, 103, 24, 137, 203, 48, 31, 141, 198,
        143, 170, 200, 116, 220, 201, 93, 92, 49, 164,
        112, 136, 97, 44, 159, 13, 43, 135, 80, 130,
        84, 100, 38, 125, 3, 64, 52, 75, 28, 115,
        209, 196, 253, 59, 204, 251, 127, 171, 230, 62,
        91, 165, 173, 4, 35, 156, 20, 81, 34, 240,
        41, 121, 113, 126, 255, 140, 14, 226, 12, 239,
        188, 114, 117, 111, 55, 161, 236, 211, 142, 98,
        139, 134, 16, 232, 8, 119, 17, 190, 146, 79,
        36, 197, 50, 54, 157, 207, 243, 166, 187, 172,
        94, 108, 169, 19, 87, 37, 181, 227, 189, 168,
        58, 1, 5, 89, 42, 70
    ];

    public bool IsNeedReverse = BitConverter.IsLittleEndian;

    public Skip32(byte[] key)
    {
        if (key != null)
        {
            if (key.Length != 10)
            {
                throw new ArgumentOutOfRangeException("key", $"Key must be {10} bytes");
            }
            _key = key;
            return;
        }
        throw new ArgumentNullException("key", "Key must not be null");
    }

    public Skip32(string key, Skip32CipherKeyFormat format)
    {
        if (string.IsNullOrEmpty(key))
        {
            throw new ArgumentNullException("key", "Key must not be null or empty");
        }
        byte[] array;
        if (format == Skip32CipherKeyFormat.Base64)
        {
            array = Convert.FromBase64String(key);
        }
        else
        {
            if (format != Skip32CipherKeyFormat.HexString)
            {
                throw new ArgumentOutOfRangeException("format", "Invalid key format: " + format);
            }
            if (key.Length != 20)
            {
                throw new ArgumentOutOfRangeException("key", $"Hexadecimal key strings must be {20} characters");
            }
            array = new byte[10];
            for (var i = 0; i < 10; i++)
            {
                var value = int.Parse(key.Substring(i * 2, 2), NumberStyles.HexNumber);
                array[i] = Convert.ToByte(value);
            }
        }
        if (array.Length != 10)
        {
            throw new ArgumentOutOfRangeException("key", $"Key must resolve to {10} bytes");
        }
        _key = array;
    }

    private static byte[] Reverse(byte[] input, int start = 0)
    {
        var array = new byte[4];
        for (var i = 0; i < 4; i++)
        {
            array[i] = input[start + 3 - i];
        }
        return array;
    }

    public uint Encrypt(uint value)
 => (uint)Encrypt((int)value);

    public int Encrypt(int value)
    {
        var input = BitConverter.GetBytes(value);
        if (IsNeedReverse)
        {
            input = Reverse(input);
        }
        var array = skip32(_key, input, 0, true);
        if (IsNeedReverse)
        {
            array = Reverse(array);
        }
        return BitConverter.ToInt32(array, 0);
    }

    public byte[] Encrypt(byte[] value)
    {
        if (value == null)
        {
            throw new ArgumentNullException("value", "Value must not be null");
        }
        if (value.Length != 4)
        {
            throw new ArgumentOutOfRangeException("value", $"Value must be {4} bytes");
        }
        return skip32(_key, value, 0, true);
    }

    public byte[] Encrypt(byte[] value, int start)
    {
        if (value == null)
        {
            throw new ArgumentNullException("value", "Value must not be null");
        }
        if (value.Length - start < 4)
        {
            throw new ArgumentOutOfRangeException("start", $"Start must be less than or equal to value.Length - {4}");
        }
        return skip32(_key, value, start, true);
    }

    public uint Decrypt(uint value)
 => (uint)Decrypt((int)value);

    public int Decrypt(int value)
    {
        var input = BitConverter.GetBytes(value);
        if (IsNeedReverse)
        {
            input = Reverse(input);
        }
        var array = skip32(_key, input, 0, false);
        if (IsNeedReverse)
        {
            array = Reverse(array);
        }
        return BitConverter.ToInt32(array, 0);
    }

    public byte[] Decrypt(byte[] value)
    {
        if (value != null)
        {
            if (value.Length != 4)
            {
                throw new ArgumentOutOfRangeException("value", $"Value must be {4} bytes");
            }
            return skip32(_key, value, 0, false);
        }
        throw new ArgumentNullException("value", "Value must not be null");
    }

    public byte[] Decrypt(byte[] value, int start = 0)
    {
        if (value == null)
        {
            throw new ArgumentNullException("value", "Value must not be null");
        }
        if (value.Length - start < 4)
        {
            throw new ArgumentOutOfRangeException("start", $"Start must be less than or equal to value.Length - {4}");
        }
        return skip32(_key, value, start, false);
    }

    private byte[] skip32(byte[] key, byte[] input, int start, bool isEncrypt)
    {
        int num;
        int k;
        if (isEncrypt)
        {
            num = 1;
            k = 0;
        }
        else
        {
            num = -1;
            k = 23;
        }
        var array = new byte[4];
        array[2] = input[start];
        array[3] = input[start + 1];
        array[0] = input[start + 2];
        array[1] = input[start + 3];
        for (var i = 0; i < 12; i++)
        {
            var lowByte = array[2];
            var highByte = array[3];
            crypt();
            array[0] ^= lowByte;
            array[1] ^= highByte;
            k += num;
            lowByte = array[0];
            highByte = array[1];
            crypt();
            array[2] ^= lowByte;
            array[3] ^= highByte;
            k += num;
            void crypt()
            {
                var num2 = 4 * k;
                lowByte ^= _ftable[highByte ^ key[num2 % 10]];
                highByte ^= _ftable[lowByte ^ key[(num2 + 1) % 10]];
                lowByte ^= _ftable[highByte ^ key[(num2 + 2) % 10]];
                highByte ^= _ftable[lowByte ^ key[(num2 + 3) % 10]];
                highByte ^= (byte)k;
            }
        }
        return array;
    }
}
