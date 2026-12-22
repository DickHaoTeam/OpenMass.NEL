using System.Collections.Generic;
using DotNetty.Buffers;
using DotNetty.Codecs;
using DotNetty.Transport.Channels;

namespace Mass.Game.Proxy.Codec;

public class CipherDecoder(CipherBase cipher) : ByteToMessageDecoder
{
    protected override void Decode(IChannelHandlerContext context, IByteBuffer input, List<object> output) =>
        output.Add(cipher.Decipher(context, input));
}
