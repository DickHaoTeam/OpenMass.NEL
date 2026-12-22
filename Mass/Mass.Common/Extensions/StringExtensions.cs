using System;
using System.Globalization;
using System.Text;

namespace Mass.Common.Extensions;

public static class StringExtensions
{
    public static string Substring(this string source, string start, string end,
        StringComparison comparison = StringComparison.Ordinal)
    {
        if (string.IsNullOrEmpty(source) || string.IsNullOrEmpty(start) || string.IsNullOrEmpty(end))
            return string.Empty;
        var num = source.IndexOf(start, comparison);
        if (num < 0) return string.Empty;
        num += start.Length;
        var num2 = source.IndexOf(end, num, comparison);
        if (num2 < 0 || num2 <= num) return string.Empty;
        var num3 = num;
        return source.Substring(num3, num2 - num3);
    }

    public static byte[] HexToBytes(this string hex)
    {
        var array = new byte[hex.Length / 2];
        for (var i = 0; i < array.Length; i++)
            try
            {
                array[i] = byte.Parse(hex.Substring(i * 2, 2), NumberStyles.HexNumber);
            }
            catch (Exception innerException)
            {
                throw new FormatException("hex is not a valid hex number!", innerException);
            }

        return array;
    }

    public static string ToBase64(this string input, Encoding? encoding = null)
        => Convert.ToBase64String((encoding ?? Encoding.UTF8).GetBytes(input));
}
