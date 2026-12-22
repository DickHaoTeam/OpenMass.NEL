using System;
using System.Collections.Generic;
using System.Text;

namespace Mass.Game.Launcher.Cpp;

public static class CppGameConfigCipher
{
    public static string Encrypt(string data)
 => Encrypt(data, "942894570397f6d1c9cca2535ad18a2b");

    public static string Encrypt(string data, string key)
    {
        if (string.IsNullOrEmpty(data))
        {
            return data;
        }
        var v = Encoding.UTF8.GetBytes(data.PadRight(32, '\0')).ToInt64Array();
        var k = Encoding.UTF8.GetBytes(key.PadRight(32, '\0')).ToInt64Array();
        var longArray = EncryptBlocks(v, k);
        return "!x19sign!" + longArray.ToHexString();
    }

    public static string Decrypt(string data)
 => Decrypt(data, "942894570397f6d1c9cca2535ad18a2b");

    public static string Decrypt(string data, string key)
    {
        if (string.IsNullOrWhiteSpace(data) || !data.StartsWith("!x19sign!"))
        {
            return data;
        }
        var hexString = data.Remove(0, "!x19sign!".Length);
        var bytes = DecryptBlocks(k: Encoding.UTF8.GetBytes(key.PadRight(32, '\0')).ToInt64Array(), v: hexString.HexStringToLongArray()).ToByteArray();
        return Encoding.UTF8.GetString(bytes).TrimEnd('\0');
    }

    private static long[] EncryptBlocks(long[] v, long[] k)
    {
        var num = v.Length;
        if (num < 1)
        {
            return v;
        }
        var z = v[num - 1];
        var num2 = v[0];
        var num3 = 0L;
        var num4 = 6 + 52 / num;
        while (num4-- > 0)
        {
            num3 += 2654435769u;
            var e = (num3 >> 2) & 3;
            int i;
            for (i = 0; i < num - 1; i++)
            {
                num2 = v[i + 1];
                z = (v[i] += CalculateMix(z, num2, num3, k, (uint)i, e));
            }
            num2 = v[0];
            z = (v[num - 1] += CalculateMix(z, num2, num3, k, (uint)i, e));
        }
        return v;
    }

    private static long[] DecryptBlocks(long[] v, long[] k)
    {
        var num = v.Length;
        if (num < 1)
        {
            return v;
        }
        var num2 = v[num - 1];
        var y = v[0];
        for (var num3 = (6 + 52 / num) * 2654435769u; num3 != 0L; num3 -= 2654435769u)
        {
            var e = (num3 >> 2) & 3;
            int num4;
            for (num4 = num - 1; num4 > 0; num4--)
            {
                num2 = v[num4 - 1];
                y = (v[num4] -= CalculateMix(num2, y, num3, k, (uint)num4, e));
            }
            num2 = v[num - 1];
            y = (v[0] -= CalculateMix(num2, y, num3, k, (uint)num4, e));
        }
        return v;
    }

    private static long CalculateMix(long z, long y, long sum, long[] k, uint p, long e)
 => (((z >> 5) ^ (y << 2)) + ((y >> 3) ^ (z << 4))) ^ ((sum ^ y) + (k[(int)(p & 3) ^ e] ^ z));

    private static long[] ToInt64Array(this byte[] byteArray)
    {
        var num = ((byteArray.Length % 8 != 0) ? 1 : 0) + byteArray.Length / 8;
        var array = new long[num];
        for (var i = 0; i < num - 1; i++)
        {
            array[i] = BitConverter.ToInt64(byteArray, i * 8);
        }
        var array2 = new byte[8];
        Array.Copy(byteArray, (num - 1) * 8, array2, 0, byteArray.Length - (num - 1) * 8);
        array[num - 1] = BitConverter.ToInt64(array2, 0);
        return array;
    }

    private static byte[] ToByteArray(this long[] longArray)
    {
        var list = new List<byte>(longArray.Length * 8);
        for (var i = 0; i < longArray.Length; i++)
        {
            list.AddRange(BitConverter.GetBytes(longArray[i]));
        }
        return [.. list];
    }

    private static string ToHexString(this long[] longArray)
    {
        StringBuilder stringBuilder = new();
        for (var i = 0; i < longArray.Length; i++)
        {
            stringBuilder.Append(longArray[i].ToString("x16"));
        }
        return stringBuilder.ToString();
    }

    private static long[] HexStringToLongArray(this string hexString)
    {
        var num = hexString.Length / 16;
        var array = new long[num];
        for (var i = 0; i < num; i++)
        {
            array[i] = Convert.ToInt64(hexString.Substring(i * 16, 16), 16);
        }
        return array;
    }
}
