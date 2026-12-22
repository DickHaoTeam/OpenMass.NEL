using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Mass.Application.Desktop.Security;

namespace Mass.Application.Desktop.Pc4399;

public static class Web4399Action
{
    public static string Encode4399(string value, string key)
    {
        var s = JsEncrypt.EncodeUriComponent(value);
        var bytes = Encoding.ASCII.GetBytes(s);
        var bytes2 = Encoding.ASCII.GetBytes(key);
        var num = bytes2.Length;
        if ((num > 24 || num == 0))
        {
            throw new ArgumentException("The JavaScript implementation accepts a 1..24 character key.", "key");
        }
        var array = new byte[(bytes.Length + 7) / 8 * 8];
        Buffer.BlockCopy(bytes, 0, array, 0, bytes.Length);
        byte[] inArray;
        using (var symmetricAlgorithm = CreateAlgorithm(bytes2))
        {
            using ICryptoTransform cryptoTransform = symmetricAlgorithm.CreateEncryptor();
            using MemoryStream memoryStream = new();
            if (array.Length != 0)
            {
                memoryStream.Write(cryptoTransform.TransformFinalBlock(array, 0, array.Length));
            }
            inArray = memoryStream.ToArray();
        }
        return "0x" + Convert.ToHexString(inArray).ToLowerInvariant();
    }

    private static SymmetricAlgorithm CreateAlgorithm(byte[] key)
    {
        if (key.Length <= 8)
        {
            var dES = DES.Create();
            dES.Mode = CipherMode.ECB;
            dES.Padding = PaddingMode.None;
            dES.Key = [.. key, .. new byte[8 - key.Length]];
            dES.IV = new byte[8];
            return dES;
        }
        var tripleDES = TripleDES.Create();
        tripleDES.Mode = CipherMode.ECB;
        tripleDES.Padding = PaddingMode.None;
        tripleDES.Key = [.. key, .. new byte[24 - key.Length]];
        tripleDES.IV = new byte[8];
        return tripleDES;
    }
}
