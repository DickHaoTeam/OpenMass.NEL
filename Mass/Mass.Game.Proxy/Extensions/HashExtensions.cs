using System;
using System.Numerics;
using System.Security.Cryptography;

namespace Mass.Game.Proxy.Extensions;

public static class HashExtensions
{
    public static string Sha1AsBigInteger(this byte[] data)
    {
        var array = SHA1.HashData(data);
        Array.Reverse(array);
        var bigInteger = new BigInteger(array);
        if (!(bigInteger < 0L)) return bigInteger.ToString("x").TrimStart('0');
        return "-" + (-bigInteger).ToString("x").TrimStart('0');
    }
}
