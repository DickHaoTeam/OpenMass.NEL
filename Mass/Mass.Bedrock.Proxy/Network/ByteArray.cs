using System;
using DotNetty.Buffers;

namespace Mass.Bedrock.Proxy.Network;

public static class ByteArray
{
    public static byte[] ReadAsBytes(this IByteBuffer buffer)
 => buffer.ReadAsBytes(buffer.ReadableBytes);

    public static byte[] ReadAsBytes(this IByteBuffer buffer, int length)
    {
        var readableBytes = buffer.ReadableBytes;
        if (length <= readableBytes)
        {
            var array = new byte[length];
            buffer.ReadBytes(array);
            return array;
        }
        throw new InvalidOperationException($"Not enough bytes in buffer, expected {length}, but got {readableBytes}");
    }
}
