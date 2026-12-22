using DotNetty.Buffers;
using DotNetty.Transport.Channels;
using Org.BouncyCastle.Crypto.Engines;
using Org.BouncyCastle.Crypto.Modes;
using Org.BouncyCastle.Crypto.Parameters;

namespace Mass.Game.Proxy.Codec;

public class CipherBase
{
    private readonly CfbBlockCipher _cipher;

    public CipherBase(bool forEncryption, byte[] key)
    {
        _cipher = new CfbBlockCipher(new AesEngine(), 8);
        _cipher.Init(forEncryption, new ParametersWithIV(new KeyParameter(key), key));
    }

    public IByteBuffer Decipher(IChannelHandlerContext context, IByteBuffer input)
    {
        var readableBytes = input.ReadableBytes;
        var byteBuffer = context.Allocator.HeapBuffer(readableBytes);
        var num = input.ReaderIndex + input.ArrayOffset + readableBytes;
        var num2 = byteBuffer.ArrayOffset;
        for (var i = input.ReaderIndex + input.ArrayOffset; i < num; i++)
        {
            _cipher.ProcessBlock(input.Array, i, byteBuffer.Array, num2);
            num2++;
        }

        byteBuffer.SetWriterIndex(readableBytes);
        input.SkipBytes(readableBytes);
        return byteBuffer;
    }

    public void Encipher(IByteBuffer message, IByteBuffer output)
    {
        var readableBytes = message.ReadableBytes;
        output.EnsureWritable(readableBytes);
        var num = readableBytes + message.ArrayOffset + message.ReaderIndex;
        var num2 = output.ArrayOffset;
        output.SetWriterIndex(readableBytes);
        for (var i = message.ArrayOffset + message.ReaderIndex; i < num; i++)
        {
            _cipher.ProcessBlock(message.Array, i, output.Array, num2);
            num2++;
        }

        message.SkipBytes(readableBytes);
    }
}
