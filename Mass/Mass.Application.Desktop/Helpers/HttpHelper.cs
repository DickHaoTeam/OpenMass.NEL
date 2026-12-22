using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Mass.Common.Helpers;

namespace Mass.Application.Desktop.Helpers;

public static class HttpHelper
{
    private static readonly byte[][] Keys = [.. new string[16]
    {
        "MK6mipwmOUedplb6", "OtEylfId6dyhrfdn", "VNbhn5mvUaQaeOo9", "bIEoQGQYjKd02U0J", "fuaJrPwaH2cfXXLP", "LEkdyiroouKQ4XN1", "jM1h27H4UROu427W", "DhReQada7gZybTDk", "ZGXfpSTYUvcdKqdY", "AZwKf7MWZrJpGR5W",
        "amuvbcHw38TcSyPU", "SI4QotspbjhyFdT0", "VP4dhjKnDGlSJtbB", "UXDZx4KhZywQ2tcn", "NIK73ZNvNqzva4kd", "WeiW7qU766Q1YQZI"
    }.Select((string k) => Encoding.ASCII.GetBytes(k))];

    public static byte[] Encrypt(string data)
 => Encrypt(Encoding.UTF8.GetBytes(data));

    private static byte[] Encrypt(byte[] bodyIn)
    {
        var array = new byte[(int)Math.Ceiling((bodyIn.Length + 16) / 16.0) * 16];
        Array.Copy(bodyIn, array, bodyIn.Length);
        var bytes = Encoding.ASCII.GetBytes(RandomHelper.GetString(16, "abcdefghijklmnopqrstuvwxyz"));
        for (var i = 0; i < bytes.Length; i++)
        {
            array[i + bodyIn.Length] = bytes[i];
        }
        var b = (byte)((Random.Shared.Next(0, Keys.Length) << 4) | 2);
        var bytes2 = Encoding.ASCII.GetBytes(RandomHelper.GetString(16, "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz"));
        var rgbKey = PickKey(b);
        using var aes = Aes.Create();
        aes.Padding = PaddingMode.None;
        using ICryptoTransform cryptoTransform = aes.CreateEncryptor(rgbKey, bytes2);
        var array2 = cryptoTransform.TransformFinalBlock(array, 0, array.Length);
        var array3 = new byte[16 + array2.Length + 1];
        Array.Copy(bytes2, array3, 16);
        Array.Copy(array2, 0, array3, 16, array2.Length);
        array3[^1] = b;
        return array3;
    }

    public static string Decrypt(byte[] body)
    {
        if (body.Length >= 18)
        {
            var rgbKey = PickKey(body[^1]);
            byte[] array = [.. body.Skip(16).Take(body.Length - 1 - 16)];
            byte[] rgbIV = [.. body.Take(16)];
            using var aes = Aes.Create();
            aes.Padding = PaddingMode.None;
            using ICryptoTransform cryptoTransform = aes.CreateDecryptor(rgbKey, rgbIV);
            var array2 = cryptoTransform.TransformFinalBlock(array, 0, array.Length);
            var num = 0;
            var num2 = array2.Length - 1;
            while (num < 16)
            {
                if (array2[num2--] != 0)
                {
                    num++;
                }
            }
            byte[] bytes = [.. array2.Take(num2 + 1)];
            return Encoding.UTF8.GetString(bytes);
        }
        throw new ArgumentException("Input body too short");
    }

    private static byte[] PickKey(byte query)
 => Keys[(query >> 4) & 0xF];
}
