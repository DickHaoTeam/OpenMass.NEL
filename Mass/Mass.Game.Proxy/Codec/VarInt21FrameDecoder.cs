using System.Collections.Generic;
using DotNetty.Buffers;
using DotNetty.Codecs;
using DotNetty.Transport.Channels;
using Mass.Game.Proxy.Network;

namespace Mass.Game.Proxy.Codec;

public class VarInt21FrameDecoder : ByteToMessageDecoder
{
    protected override void Decode(IChannelHandlerContext context, IByteBuffer message, List<object> output)
    {
        message.MarkReaderIndex();
        var array = new byte[3];
        var num = 0;
        while (true)
        {
            if (num >= array.Length) return;
            if (message.IsReadable())
            {
                array[num] = message.ReadByte();
                if (array[num] < 128) break;
                num++;
                continue;
            }

            message.ResetReaderIndex();
            return;
        }

        var num2 = VarInt.ReadVarInt(array);
        if (message.ReadableBytes >= num2)
            output.Add(message.ReadBytes(num2));
        else
            message.ResetReaderIndex();
    }
}
