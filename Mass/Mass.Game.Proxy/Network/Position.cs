namespace Mass.Game.Proxy.Network;

public readonly struct Position(long x, long y, long z)
{
    public readonly long X = x;

    public readonly long Y = y;

    public readonly long Z = z;

    public long Encoded => ((X & 0x3FFFFFF) << 38) | ((Z & 0x3FFFFFF) << 12) | (Y & 0xFFF);

    public Position(long encoded)
        : this(encoded >> 38, (encoded << 52) >> 52, (encoded << 26) >> 38)
    {
    }
}
