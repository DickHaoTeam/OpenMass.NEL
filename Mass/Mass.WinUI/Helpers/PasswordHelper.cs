using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Mass.Common.Helpers;

namespace Mass.WinUI.Helpers;

public static class PasswordHelper
{
    public static byte[] Encrypt(string password)
    {
        if (string.IsNullOrEmpty(password)) return [];
        var bytes = Encoding.UTF8.GetBytes(password);
        using var aes = CreatePasswordAes();
        aes.GenerateKey();
        aes.GenerateIV();
        using var cryptoTransform = aes.CreateEncryptor(aes.Key, aes.IV);
        var second = cryptoTransform.TransformFinalBlock(bytes, 0, bytes.Length);
        return ProtectedData.Protect([.. aes.Key, .. aes.IV, .. second], null, DataProtectionScope.LocalMachine);
    }

    public static string Decrypt(byte[] password)
    {
        if (password.Length == 0) return string.Empty;

        try
        {
            var source = ProtectedData.Unprotect(password, null, DataProtectionScope.LocalMachine);
            using var aes = CreatePasswordAes();
            aes.Key = [.. source.Take(16)];
            aes.IV = [.. source.Skip(16).Take(16)];
            byte[] array = [.. source.Skip(32)];
            using var cryptoTransform = aes.CreateDecryptor(aes.Key, aes.IV);
            var bytes = cryptoTransform.TransformFinalBlock(array, 0, array.Length);
            return Encoding.UTF8.GetString(bytes);
        }
        catch (Exception exception)
        {
            ConfigHelper.Logger.Warning(exception, "Failed to decrypt the Mass account password.");
        }

        return string.Empty;

    }

    private static Aes CreatePasswordAes()
    {
        var aes = Aes.Create();
        aes.Mode = CipherMode.CBC;
        aes.Padding = PaddingMode.PKCS7;
        aes.KeySize = 128;
        aes.BlockSize = 128;
        return aes;
    }
}
