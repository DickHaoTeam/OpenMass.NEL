using System;
using System.Security.Cryptography;
using System.Text;

namespace Mass.Application.Desktop.Security;

public static class JsEncrypt
{
    public static string Encrypt(string password)
    {
        ArgumentNullException.ThrowIfNull(password, "password");
        using var rSA = RSA.Create();
        rSA.ImportSubjectPublicKeyInfo(Convert.FromBase64String("MIIBIjANBgkqhkiG9w0BAQEFAAOCAQ8AMIIBCgKCAQEA1ptML8Nx+t4+kRbzjDqbXF7Pj+KxiQgN3xYPOSDGObRkZpJREbK9NkuU72dBo2lM1lzEoTso8uinKNVhW4qYZYzq/7FxhWRt6k+YI59ElmiZ5rePIzzG6DNOnNBlOANdUpdHk12p020tSx/m9sR+LvHXaXRuRprVOv2sZbL/8LQOp+grvPOLDRAmFPR6rChXRvdnZiCq8+FxkNGvQuvFjEnexhNaD1dXxwk4bbNZ7vEcpxJypAHpWOGDKEL8jNvBZHMlqyqm29JwanR5tauJbW4ua2+p4C85LaUfK7VAhwVWwE4XgFaRZKr1au+AWgc5psMhEmTt9TZpVuqf9GUAywIDAQAB"), out var _);
        return EncodeUriComponent(Convert.ToBase64String(rSA.Encrypt(Encoding.UTF8.GetBytes(password), RSAEncryptionPadding.Pkcs1)));
    }

    public static string EncodeUriComponent(string value)
    {
        var bytes = Encoding.UTF8.GetBytes(value);
        var stringBuilder = new StringBuilder(bytes.Length);
        var array = bytes;
        for (var i = 0; i < array.Length; i++)
        {
            var b = array[i];
            var value2 = (char)b;
            if (b < 128 && "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789-_.!~*'()".IndexOf(value2) >= 0)
            {
                stringBuilder.Append(value2);
            }
            else
            {
                stringBuilder.Append('%').Append(b.ToString("X2"));
            }
        }
        return stringBuilder.ToString();
    }
}
