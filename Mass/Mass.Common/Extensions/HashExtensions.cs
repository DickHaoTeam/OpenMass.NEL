using System.Security.Cryptography;
using System.Text;

namespace Mass.Common.Extensions;

public static class HashExtensions
{
    public static string Md5Hex(this string source, bool upperCase = true)
        => Encoding.UTF8.GetBytes(source).Md5Hex(upperCase);

    public static string Sha256Hex(this string source, bool upperCase = true)
        => Encoding.UTF8.GetBytes(source).Sha256Hex(upperCase);

    public static byte[] Md5(this string source)
        => Encoding.UTF8.GetBytes(source).Md5();

    public static byte[] Sha256(this string source)
        => Encoding.UTF8.GetBytes(source).Sha256();

    public static string Md5Hex(this byte[] source, bool upperCase = true)
        => source.Md5().ToHex(upperCase);

    public static string Sha256Hex(this byte[] source, bool upperCase = true)
        => source.Sha256().ToHex(upperCase);

    public static byte[] Md5(this byte[] source)
        => MD5.HashData(source);

    public static byte[] Sha256(this byte[] source)
        => SHA256.HashData(source);

    public static string Sha1Hex(this string source, bool upperCase = true)
        => Encoding.UTF8.GetBytes(source).Sha1Hex(upperCase);

    public static byte[] Sha1(this string source)
        => Encoding.UTF8.GetBytes(source).Sha1();

    public static string Sha1Hex(this byte[] source, bool upperCase = true)
        => source.Sha1().ToHex(upperCase);

    public static byte[] Sha1(this byte[] source)
        => SHA1.HashData(source);
}
