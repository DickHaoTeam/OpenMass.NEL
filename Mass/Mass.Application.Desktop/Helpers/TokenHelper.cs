using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using Mass.Application.Desktop.Security;
using Mass.Common.Extensions;

namespace Mass.Application.Desktop.Helpers;

public static class TokenHelper
{
    public static string ComputeDynamicToken(string path, string body, string token)
    {
        path = (Uri.TryCreate(path, UriKind.Absolute, out var result) ? result.AbsolutePath : path);
        var source = token.Md5Hex(upperCase: false) + body + "0eGsBkhl" + path;
        var bytes = Encoding.UTF8.GetBytes(source.Md5Hex(upperCase: false));
        var text = bytes.ToBinary();
        var text2 = text;
        text = text2.Substring(6, text2.Length - 6) + text.Substring(0, 6);
        ProcessBinaryBlock(text, bytes);
        return (Convert.ToBase64String(bytes, 0, 12) + "1").Replace('+', 'm').Replace('/', 'o');
    }

    private static void ProcessBinaryBlock(string secretBinary, byte[] httpToken)
    {
        for (var i = 0; i < secretBinary.Length / 8; i++)
        {
            ReadOnlySpan<char> readOnlySpan = secretBinary.AsSpan(i * 8, Math.Min(8, secretBinary.Length - i * 8));
            byte b = 0;
            for (var j = 0; j < readOnlySpan.Length; j++)
            {
                if (readOnlySpan[7 - j] == '1')
                {
                    b |= (byte)(1 << j);
                }
            }
            httpToken[i] ^= b;
        }
    }

    public static string GetEncryptToken(string token)
    {
        var bytes = Encoding.UTF8.GetBytes(token);
        var array = new byte[bytes.Length + 16];
        RandomNumberGenerator.Fill(array.AsSpan(0, 8));
        bytes.CopyTo(array, 8);
        RandomNumberGenerator.Fill(array.AsSpan(8 + bytes.Length, 8));
        using var aes = CreateTokenAes();
        using ICryptoTransform cryptoTransform = aes.CreateEncryptor();
        return cryptoTransform.TransformFinalBlock(array, 0, array.Length).ToHex(toUpper: true);
    }

    public static string GetDecryptToken(string token)
    {
        var array = token.HexToBytes();
        using var aes = CreateTokenAes();
        using ICryptoTransform cryptoTransform = aes.CreateDecryptor();
        var array2 = cryptoTransform.TransformFinalBlock(array, 0, array.Length);
        if (array2.Length >= 16)
        {
            return Encoding.UTF8.GetString(array2.AsSpan(8, array2.Length - 16));
        }
        throw new CryptographicException("The decrypted token payload is too short.");
    }

    private static Aes CreateTokenAes()
    {
        var aes = Aes.Create();
        aes.Mode = CipherMode.CBC;
        aes.Padding = PaddingMode.None;
        aes.KeySize = 128;
        aes.BlockSize = 128;
        aes.Key = "debbde3548928fab"u8.ToArray();
        aes.IV = "afd4c5c5a7c456a1"u8.ToArray();
        return aes;
    }

    public static string GetMd5Token(string token)
 => Convert.ToBase64String(Encoding.UTF8.GetBytes(token).Md5());

    public static Tuple<ChaChaX, ChaChaX, byte[], byte[]> GenerateKey(string md5Token)
    {
        var bytes = RandomNumberGenerator.GetBytes(16);
        var array = Convert.FromBase64String(md5Token);
        var array2 = array;
        var array3 = bytes;
        var num = 0;
        var array4 = new byte[array2.Length + array3.Length];
        var readOnlySpan = new ReadOnlySpan<byte>(array2);
        readOnlySpan.CopyTo(new Span<byte>(array4).Slice(num, readOnlySpan.Length));
        num += readOnlySpan.Length;
        var readOnlySpan2 = new ReadOnlySpan<byte>(array3);
        readOnlySpan2.CopyTo(new Span<byte>(array4).Slice(num, readOnlySpan2.Length));
        num += readOnlySpan2.Length;
        var key = array4;
        array4 = bytes;
        array3 = array;
        num = 0;
        array2 = new byte[array4.Length + array3.Length];
        readOnlySpan2 = new ReadOnlySpan<byte>(array4);
        readOnlySpan2.CopyTo(new Span<byte>(array2).Slice(num, readOnlySpan2.Length));
        num += readOnlySpan2.Length;
        readOnlySpan = new ReadOnlySpan<byte>(array3);
        readOnlySpan.CopyTo(new Span<byte>(array2).Slice(num, readOnlySpan.Length));
        num += readOnlySpan.Length;
        var item = new ChaChaX(array2, ChaChaX.ChaChaIv, 8, forEncryption: false);
        var item2 = new ChaChaX(key, ChaChaX.ChaChaIv, 8, forEncryption: true);
        return new Tuple<ChaChaX, ChaChaX, byte[], byte[]>(item, item2, bytes, array);
    }

    public static byte[] EncryptKey(byte[] data, byte[] key)
    {
        using var aes = Aes.Create();
        aes.Key = key;
        aes.Mode = CipherMode.ECB;
        using ICryptoTransform transform = aes.CreateEncryptor();
        using MemoryStream memoryStream = new();
        using var cryptoStream = new CryptoStream(memoryStream, transform, CryptoStreamMode.Write);
        cryptoStream.Write(data, 0, data.Length);
        return memoryStream.ToArray();
    }
}
