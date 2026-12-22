using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace Mass.Game.Proxy.Protocols.OhMyGod;

public static class OhMyGodEncryption
{
    public static string EncryptData(string input) =>
        DesEncryptBytes("!QAZ@WSX#EDC$RFV%TGB^YHN&UJM*IK<(OL>)P:?",
            Encoding.UTF8.GetBytes(DesEncrypt("1qaz2wsx3edc4ds6g4f4g65a7ujm8ik,9ol.0p;/", input))).ToBase32()
        .Replace("=", "");

    private static string DesEncrypt(string key, string data)
    {
        return Convert.ToBase64String(DesEncryptBytes(key, Encoding.UTF8.GetBytes(data)))
            .Replace('+', '-').Replace('/', '_')
            .TrimEnd('=');
    }

    private static byte[] DesEncryptBytes(string key, byte[] data)
    {
        byte[] key2 = [.. SHA1.HashData(Encoding.UTF8.GetBytes(key)).Take(8)];
        using var dES = DES.Create();
        dES.Key = key2;
        dES.Mode = CipherMode.ECB;
        dES.Padding = PaddingMode.PKCS7;
        using var cryptoTransform = dES.CreateEncryptor();
        return cryptoTransform.TransformFinalBlock(data, 0, data.Length);
    }

    private static string ToBase32(this byte[]? data)
    {
        if (data == null || data.Length == 0) return string.Empty;
        var stringBuilder = new StringBuilder((data.Length * 8 + 4) / 5);
        var num = 0;
        var num2 = 0;
        for (var i = 0; i < data.Length; i++)
        {
            var b = data[i];
            num = (num << 8) | b;
            num2 += 8;
            while (num2 >= 5)
            {
                num2 -= 5;
                var index = (num >> num2) & 0x1F;
                stringBuilder.Append("ABCDEFGHIJKLMNOPQRSTUVWXYZ234567"[index]);
            }
        }

        if (num2 > 0)
        {
            var index2 = (num << (5 - num2)) & 0x1F;
            stringBuilder.Append("ABCDEFGHIJKLMNOPQRSTUVWXYZ234567"[index2]);
        }

        while (stringBuilder.Length % 8 != 0) stringBuilder.Append('=');
        return stringBuilder.ToString();
    }
}
