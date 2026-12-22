using DotNetty.Buffers;
using DotNetty.Codecs;
using DotNetty.Transport.Channels;
using Mass.Game.Proxy.Network;

namespace Mass.Game.Proxy.Codec;

public class VarInt21LengthFieldPrepender : MessageToByteEncoder<IByteBuffer>
{
    protected override void Encode(IChannelHandlerContext context, IByteBuffer message, IByteBuffer output)
    {
        var readableBytes = message.ReadableBytes;
        if (readableBytes == 0)
            throw new EncoderException("Cannot frame an empty Minecraft packet (missing packet ID).");
        var byteSize = VarInt.GetByteSize(readableBytes);
        if (byteSize <= 3)
        {
            output.EnsureWritable(byteSize + readableBytes);
            output.WriteVarInt(readableBytes);
            output.WriteBytes(message, message.ReaderIndex, readableBytes);
            return;
        }

        throw new EncoderException($"unable to fit {readableBytes} into 3");
    }
}
