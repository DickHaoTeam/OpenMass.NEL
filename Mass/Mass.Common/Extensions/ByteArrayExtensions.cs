using System;
using System.Text;

namespace Mass.Common.Extensions;

public static class ByteArrayExtensions
{
    public static string ToBinary(this byte[] buffer)
    {
        var stringBuilder = new StringBuilder(buffer.Length * 8);
        for (var i = 0; i < buffer.Length; i++)
        {
            var text = Convert.ToString(buffer[i], 2);
            for (var j = 0; j < 8 - text.Length; j++) stringBuilder.Append('0');
            stringBuilder.Append(text);
        }

        return stringBuilder.ToString();
    }

    public static string ToHex(this byte[] bytes, bool toUpper = false)
    {
        StringBuilder stringBuilder = new();
        foreach (var b in bytes) stringBuilder.AppendFormat(toUpper ? "{0:X2}" : "{0:x2}", b);
        return stringBuilder.ToString();
    }

    public static byte[] Xor(this byte[] buffer, byte[] bytes)
    {
        var array = new byte[buffer.Length];
        for (var i = 0; i < buffer.Length && i < bytes.Length; i++) array[i] = (byte)(bytes[i] ^ buffer[i]);
        return array;
    }

    public static string ToBase64Url(this byte[] hde)
        => Convert.ToBase64String(hde).Replace("/", "_").Replace("+", "-");
}
