using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace Mass.Common.Helpers;

public static class CryptoJsAes
{
    public const string Key = "";

    public static string Encrypt(string plainText, string password = "lzYW5qaXVqa")
    {
        var bytes = RandomNumberGenerator.GetBytes(8);
        var bytes2 = Encoding.UTF8.GetBytes(password);
        var source = EvpBytesToKey(32, 16, bytes2, bytes);
        byte[] rgbKey = [.. source.Take(32)];
        byte[] rgbIV = [.. source.Skip(32).Take(16)];
        using var aes = Aes.Create();
        aes.Padding = PaddingMode.PKCS7;
        using MemoryStream memoryStream = new();
        memoryStream.Write("Salted__"u8.ToArray(), 0, 8);
        memoryStream.Write(bytes, 0, bytes.Length);
        using var cryptoStream =
            new CryptoStream(memoryStream, aes.CreateEncryptor(rgbKey, rgbIV), CryptoStreamMode.Write);
        var bytes3 = Encoding.UTF8.GetBytes(plainText);
        cryptoStream.Write(bytes3, 0, bytes3.Length);
        cryptoStream.FlushFinalBlock();
        return Convert.ToBase64String(memoryStream.ToArray());
    }

    public static string Decrypt(string encryptedText, string password = "lzYW5qaXVqa")
    {
        var array = Convert.FromBase64String(encryptedText);
        if (array.Length < 16 || Encoding.ASCII.GetString(array, 0, 8) != "Salted__")
            throw new ArgumentException("Invalid encrypted format");
        byte[] salt = [.. array.Skip(8).Take(8)];
        byte[] buffer = [.. array.Skip(16)];
        var bytes = Encoding.UTF8.GetBytes(password);
        var source = EvpBytesToKey(32, 16, bytes, salt);
        byte[] rgbKey = [.. source.Take(32)];
        byte[] rgbIV = [.. source.Skip(32).Take(16)];
        using var aes = Aes.Create();
        aes.Padding = PaddingMode.PKCS7;
        using var stream = new MemoryStream(buffer);
        using var stream2 = new CryptoStream(stream, aes.CreateDecryptor(rgbKey, rgbIV), CryptoStreamMode.Read);
        using var streamReader = new StreamReader(stream2, Encoding.UTF8);
        return streamReader.ReadToEnd();
    }

    private static byte[] EvpBytesToKey(int keySize, int ivSize, byte[] password, byte[] salt)
    {
        List<byte> list = [];
        byte[] array = [];
        while (list.Count < keySize + ivSize)
        {
            using var mD = MD5.Create();
            if (array.Length != 0) mD.TransformBlock(array, 0, array.Length, null, 0);
            mD.TransformBlock(password, 0, password.Length, null, 0);
            mD.TransformBlock(salt, 0, salt.Length, null, 0);
            mD.TransformFinalBlock([], 0, 0);
            array = mD.Hash!;
            list.AddRange(array);
        }

        return [.. list.Take(keySize + ivSize)];
    }
}
