using System;
using System.Collections.Generic;
using System.Reflection;
using DotNetty.Buffers;
using DotNetty.Codecs;
using DotNetty.Transport.Channels;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Extensions;
using Mass.Game.Proxy.Network;
using Mass.Game.Proxy.Network.Interface;
using Mass.Game.Proxy.Network.Packet;

namespace Mass.Game.Proxy.Codec;

public class PacketDecoder(EnumPacketDirection direction, IConnection connection) : ByteToMessageDecoder
{
    protected override void Decode(IChannelHandlerContext context, IByteBuffer buffer, List<object> output)
    {
        var readerIndex = buffer.ReaderIndex;
        var id = buffer.ReadVarInt();
        var packet = PacketManager.Instance.GetPacket(connection.State, direction, connection.Version, id);
        if (packet != null)
            try
            {
                var type = packet.GetType();
                if (type.GetCustomAttribute<PacketSkipAttribute>() == null)
                {
                    packet.Read(buffer);
                    if (buffer.ReadableBytes > 0)
                        throw new DecoderException(
                            $"Packet {packet.GetStorage()} ({type.Name}) was larger than I expected, found {buffer.ReadableBytes} bytes extra whilst reading packet {packet.GetStorage(false)}");
                    buffer.SkipBytes(buffer.ReadableBytes);
                    if (!connection.HandlePacket(packet)) connection.SendPacket(direction, packet);
                    return;
                }
            }
            catch (Exception exception)
            {
                GameProxy.Logger.Error(exception, "Failed to handle packet.");
            }

        buffer.SetReaderIndex(readerIndex);
        connection.SendPacket(direction, buffer.Copy());
        buffer.SkipBytes(buffer.ReadableBytes);
    }
}
