using System.Collections.Generic;
using DotNetty.Buffers;
using DotNetty.Codecs;
using DotNetty.Transport.Channels;
using ICSharpCode.SharpZipLib.Zip.Compression;
using Mass.Game.Proxy.Network;

namespace Mass.Game.Proxy.Codec;

public class CompressionDecoder(int threshold) : ByteToMessageDecoder
{
    private readonly byte[] _buffer = new byte[4096];

    private readonly Inflater _inflater = new();
    public int Threshold = threshold;

    protected override void Decode(IChannelHandlerContext context, IByteBuffer input, List<object> output)
    {
        if (input.ReadableBytes == 0) return;
        var num = input.ReadVarInt();
        if (num == 0)
        {
            output.Add(input.ReadBytes(input.ReadableBytes));
            return;
        }

        _inflater.Reset();
        _inflater.SetInput(input.Array, input.ArrayOffset + input.ReaderIndex, input.ReadableBytes);
        input.SetReaderIndex(input.ReaderIndex + input.ReadableBytes);
        var byteBuffer = context.Allocator.HeapBuffer(num);
        if (!_inflater.IsNeedingInput && !_inflater.IsNeedingDictionary)
        {
            while (!_inflater.IsFinished)
                byteBuffer.WriteBytes(_buffer, 0, _inflater.Inflate(_buffer));
            output.Add(byteBuffer);
            return;
        }

        throw new EncoderException("Cant DeCompress Incomplete Packet");
    }
}
