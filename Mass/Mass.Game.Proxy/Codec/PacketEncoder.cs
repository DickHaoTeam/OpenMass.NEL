using System;
using DotNetty.Buffers;
using DotNetty.Codecs;
using DotNetty.Transport.Channels;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Network;
using Mass.Game.Proxy.Network.Interface;
using Mass.Game.Proxy.Network.Packet;

namespace Mass.Game.Proxy.Codec;

public class PacketEncoder(EnumPacketDirection direction, IConnection connection) : MessageToByteEncoder<IPacket>
{
    protected override void Encode(IChannelHandlerContext context, IPacket packet, IByteBuffer buffer)
    {
        var type = packet.GetType();
        try
        {
            var packetId = PacketManager.Instance.GetPacketId(connection.Version, type);
            if (packetId == -1)
                throw new EncoderException($"No packet ID registered for {type.FullName} on {connection.Version}.");
            buffer.WriteVarInt(packetId);
            packet.Write(buffer);
        }
        catch (Exception exception)
        {
            GameProxy.Logger.Error(exception, "Failed to encode {PacketType} ({Version}, {State}, {Direction}).",
                type.FullName, connection.Version, connection.State, direction);
            throw;
        }
    }
}
