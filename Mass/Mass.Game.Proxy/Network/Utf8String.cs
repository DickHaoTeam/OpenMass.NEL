using System.Text;
using DotNetty.Buffers;
using DotNetty.Codecs;

namespace Mass.Game.Proxy.Network;

public static class Utf8String
{
    private static int Utf8MaxBytes(int length)
        => length * 4;

    public static string ReadString(this IByteBuffer buffer, int max = 32767)
    {
        var num = Utf8MaxBytes(max);
        var num2 = buffer.ReadVarInt();
        if (num2 <= num)
        {
            if (num2 < 0)
                throw new DecoderException(
                    "The received encoded string buffer length is less than zero! Weird string!");
            var readableBytes = buffer.ReadableBytes;
            if (num2 <= readableBytes)
            {
                var bytes = buffer.ReadAsBytes(num2);
                var text = Encoding.UTF8.GetString(bytes);
                if (text.Length > max)
                    throw new DecoderException(
                        $"The received string length is longer than maximum allowed ({num2} > {max})");
                return text;
            }

            throw new DecoderException($"Not enough bytes in buffer, expected {num2}, but got {readableBytes}");
        }

        throw new DecoderException(
            $"The received encoded string buffer length is longer than maximum allowed ({num2} > {num})");
    }

    public static IByteBuffer WriteString(this IByteBuffer buffer, string input, int max = 32767)
    {
        if (input.Length > max)
            throw new DecoderException($"String too big (was {input.Length} characters, max {max})");
        var bytes = Encoding.UTF8.GetBytes(input);
        var num = Utf8MaxBytes(max);
        if (bytes.Length <= num)
        {
            buffer.WriteVarInt(bytes.Length);
            buffer.WriteBytes(bytes);
            return buffer;
        }

        throw new DecoderException($"String too big (was {bytes.Length} bytes encoded, max {max})");
    }
}
