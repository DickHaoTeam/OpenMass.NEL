using DotNetty.Buffers;
using DotNetty.Codecs;
using DotNetty.Transport.Channels;

namespace Mass.Game.Proxy.Codec;

public class CipherEncoder(CipherBase cipher) : MessageToByteEncoder<IByteBuffer>
{
    protected override void Encode(IChannelHandlerContext context, IByteBuffer message, IByteBuffer output) =>
        cipher.Encipher(message, output);
}
