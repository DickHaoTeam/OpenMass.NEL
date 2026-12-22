using System;
using System.Security.Cryptography;
using System.Text;

namespace Mass.Application.Helpers;

public static class RsaHelper
{
    public static string EncryptWithPublic(string plainText, string publicKeyPem)
    {
        using var rSA = RSA.Create();
        rSA.ImportFromPem(publicKeyPem.ToCharArray());
        var bytes = Encoding.UTF8.GetBytes(plainText);
        return Convert.ToBase64String(rSA.Encrypt(bytes, RSAEncryptionPadding.Pkcs1));
    }

    public static string DecryptWithPrivate(string cipherText, string privateKeyPem)
    {
        using var rSA = RSA.Create();
        rSA.ImportFromPem(privateKeyPem.ToCharArray());
        var data = Convert.FromBase64String(cipherText);
        var bytes = rSA.Decrypt(data, RSAEncryptionPadding.Pkcs1);
        return Encoding.UTF8.GetString(bytes);
    }
}
