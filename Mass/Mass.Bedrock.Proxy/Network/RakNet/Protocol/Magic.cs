using System.Linq;
using DotNetty.Buffers;
using Mass.Bedrock.Proxy.Network.RakNet.Exceptions;

namespace Mass.Bedrock.Proxy.Network.RakNet.Protocol;

public static class Magic
{
    private static readonly byte[] MagicBytes =
    [
        0, 255, 255, 0, 254, 254, 254, 254, 253, 253,
        253, 253, 18, 52, 86, 120
    ];

    public static void ReadMagic(this IByteBuffer buffer)
    {
        if (!buffer.ReadAsBytes(16).SequenceEqual(MagicBytes))
        {
            throw new RakNetException("Magic is invalid");
        }
    }

    public static void WriteMagic(this IByteBuffer buffer)
    {
        buffer.WriteBytes(MagicBytes);
    }
}
