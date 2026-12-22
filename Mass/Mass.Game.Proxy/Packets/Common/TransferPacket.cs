using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Minecraft;
using Mass.Game.Proxy.Network;
using Mass.Game.Proxy.Network.Interface;
using Mass.Game.Proxy.Network.Packet;

namespace Mass.Game.Proxy.Packets.Common;

public class TransferPacket : IPacket, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public TransferPacket(EnumProtocolVersion version)
    {
    }

    public string Host { get; set; } = string.Empty;

    public int Port { get; set; }

    public void Read(IByteBuffer buffer)
    {
        Host = buffer.ReadString();
        Port = buffer.ReadVarInt();
    }

    public void Write(IByteBuffer buffer)
    {
        buffer.WriteString(Host);
        buffer.WriteVarInt(Port);
    }

    public bool Handle(Connection connection)
    {
        connection.Proxy.TransferServerAddress = Host;
        connection.Proxy.TransferServerPort = Port;
        Host = "127.0.0.1";
        Port = connection.Proxy.ProxyPort;
        GameProxy.Logger.Information("Server transfer to {Host}:{Port} at {State}.", Host, Port, connection.State);
        return false;
    }
}
