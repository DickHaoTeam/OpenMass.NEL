using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace Mass.Common.Helpers;

public static class RandomHelper
{
    public const string Default = "";

    public const string Letters = "";

    public const string UpperHex = "";

    public const string LowerHex = "";

    public const string UpperLetters = "";

    public const string LowerLetters = "";

    public const string Numbers = "";

    public static string GetString(int length,
        string? chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789")
    {
        if (length > 0)
        {
            if (chars == null) chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789";
            var length2 = chars.Length;
            if (length2 == 0) throw new ArgumentException("Character set cannot be empty.", "chars");
            var stringBuilder = new StringBuilder(length);
            Span<byte> data = stackalloc byte[length];
            RandomNumberGenerator.Fill(data);
            for (var i = 0; i < length; i++) stringBuilder.Append(chars[data[i] % length2]);
            return stringBuilder.ToString();
        }

        return string.Empty;
    }

    public static string GetMacAddress()
    {
        var array = new byte[6];
        Random.Shared.NextBytes(array);
        array[0] = (byte)(array[0] | 2);
        return string.Join(":", array.Select(b => b.ToString("X2"))).Replace("-", ":");
    }

    public static string GetHex(int length)
    {
        var array = new byte[length];
        Random.Shared.NextBytes(array);
        return BitConverter.ToString(array);
    }
}
