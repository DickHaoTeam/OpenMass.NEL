using System;
using System.Security.Cryptography;
using System.Text;
using Mass.Common.Extensions;
using Mass.Common.Helpers;

namespace Mass.Game.Proxy.Protocols.OhMyGod;

public class OhMyGodHwid
{
    public string Hwid { get; } = GenerateHwid();

    public string HwidMd5 { get; } = GenerateMd5(RandomHelper.GetString(32, "0123456789ABCDEF"));

    private static string GenerateMd5(string input)
        => MD5.HashData(Encoding.UTF8.GetBytes(input)).ToHex();

    private static string GenerateRandomMacBytes(int byteCount)
    {
        Span<byte> buffer = stackalloc byte[byteCount];
        Random.Shared.NextBytes(buffer);
        buffer[0] &= 254;
        var stringBuilder = new StringBuilder(byteCount * 3 - 1);
        for (var i = 0; i < buffer.Length; i++)
        {
            if (i > 0) stringBuilder.Append(':');
            stringBuilder.Append(buffer[i].ToString("X2"));
        }

        return stringBuilder.ToString();
    }

    private static string GenerateRandomMac()
        => $"[{GenerateRandomMacBytes(6)}]";

    private static string GenerateRandomDiskStoreInfo()
    {
        return $"{R()}_{R()}_{R()}_{R()}.";

        static string R()
        {
            return RandomHelper.GetString(4, "0123456789ABCDEF");
        }
    }

    private static string GenerateRandomCpu()
        => "BFEBFBFF00" + RandomHelper.GetString(6, "0123456789ABCDEF");

    private static string GenerateHwid()
    {
        var mac = EncryptOrFallback(GenerateRandomMac, "123");
        var cpu = EncryptOrFallback(GenerateRandomCpu, "456");
        var disk = EncryptOrFallback(GenerateRandomDiskStoreInfo, "789");
        return (mac + cpu + disk).ToUpperInvariant().Replace("\r\n", "");
    }

    private static string EncryptOrFallback(Func<string> factory, string fallback)
    {
        try
        {
            return OhMyGodEncryption.EncryptData(factory());
        }
        catch
        {
            return fallback;
        }
    }
}
