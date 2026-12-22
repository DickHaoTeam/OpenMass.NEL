using System;
using System.Security.Cryptography;

namespace Mass.Game.Proxy.Protocols.Heypixel;

public static class JavaUuidCompat
{
    public static Guid FromFormat(string formated)
    {
        var array = formated.Split("|-|");
        if (array.Length != 2) throw new ArgumentException("Guid格式错误，应为 'long|-|long'");
        return FromLongs(leastSigBits: long.Parse(array[0]), mostSigBits: long.Parse(array[1]));
    }

    public static Guid FromLongs(long mostSigBits, long leastSigBits) => new((int)(mostSigBits >> 32),
        (short)(mostSigBits >> 16), (short)mostSigBits, (byte)(leastSigBits >> 56), (byte)(leastSigBits >> 48),
        (byte)(leastSigBits >> 40), (byte)(leastSigBits >> 32), (byte)(leastSigBits >> 24), (byte)(leastSigBits >> 16),
        (byte)(leastSigBits >> 8), (byte)leastSigBits);

    public static (long mostSigBits, long leastSigBits) ToLongs(Guid guid)
    {
        Span<byte> destination = stackalloc byte[16];
        guid.TryWriteBytes(destination);
        var item = ((ulong)destination[3] << 56) | ((ulong)destination[2] << 48) | ((ulong)destination[1] << 40) |
                   ((ulong)destination[0] << 32) | ((ulong)destination[5] << 24) | ((ulong)destination[4] << 16) |
                   ((ulong)destination[7] << 8) | destination[6];
        var item2 = (long)(((ulong)destination[8] << 56) | ((ulong)destination[9] << 48) |
                           ((ulong)destination[10] << 40) | ((ulong)destination[11] << 32) |
                           ((ulong)destination[12] << 24) | ((ulong)destination[13] << 16) |
                           ((ulong)destination[14] << 8) | destination[15]);
        return (mostSigBits: (long)item, leastSigBits: item2);
    }

    public static Guid Random()
    {
        using var randomNumberGenerator = RandomNumberGenerator.Create();
        var array = new byte[16];
        randomNumberGenerator.GetBytes(array);
        array[6] &= 15;
        array[6] |= 64;
        array[8] &= 63;
        array[8] |= 128;
        return new Guid(array);
    }
}
