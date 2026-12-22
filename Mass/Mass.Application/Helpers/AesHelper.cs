using System;
using System.Security.Cryptography;
using System.Text;

namespace Mass.Application.Helpers;

public static class AesHelper
{
    public static (string Key, string IV) GenerateKey()
    {
        using var aes = Aes.Create();
        aes.KeySize = 256;
        aes.GenerateKey();
        aes.GenerateIV();
        return (Key: Convert.ToBase64String(aes.Key), IV: Convert.ToBase64String(aes.IV));
    }

    public static string Encrypt(string plainText, string base64Key, string base64Iv)
    {
        using var aes = Aes.Create();
        aes.Key = Convert.FromBase64String(base64Key);
        aes.IV = Convert.FromBase64String(base64Iv);
        using ICryptoTransform cryptoTransform = aes.CreateEncryptor();
        var bytes = Encoding.UTF8.GetBytes(plainText);
        return Convert.ToBase64String(cryptoTransform.TransformFinalBlock(bytes, 0, bytes.Length));
    }

    public static string Decrypt(string cipherText, string base64Key, string base64Iv)
    {
        using var aes = Aes.Create();
        aes.Key = Convert.FromBase64String(base64Key);
        aes.IV = Convert.FromBase64String(base64Iv);
        using ICryptoTransform cryptoTransform = aes.CreateDecryptor();
        var array = Convert.FromBase64String(cipherText);
        var bytes = cryptoTransform.TransformFinalBlock(array, 0, array.Length);
        return Encoding.UTF8.GetString(bytes);
    }
}
