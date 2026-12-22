using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Minecraft;
using Mass.Game.Proxy.Network;
using Mass.Game.Proxy.Network.Interface;
using Mass.Game.Proxy.Network.Packet;

namespace Mass.Game.Proxy.Packets.Handshake;

[Packet(EnumConnectionState.Handshake, EnumPacketDirection.Serverbound)]
[PacketAllVersion(0)]
public class ServerboundHandshakePacket : IPacket, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public ServerboundHandshakePacket(EnumProtocolVersion version)
    {
    }

    public ServerboundHandshakePacket(EnumProtocolVersion version, string serverAddress, ushort serverPort,
        int nextState)
        : this(version)
    {
        ProtocolVersion = version;
        ServerAddress = serverAddress;
        ServerPort = serverPort;
        NextState = nextState;
    }

    public EnumProtocolVersion ProtocolVersion { get; set; }

    public string ServerAddress { get; set; } = string.Empty;

    public ushort ServerPort { get; set; }

    public int NextState { get; set; }

    public void Read(IByteBuffer buffer)
    {
        ProtocolVersion = (EnumProtocolVersion)buffer.ReadVarInt();
        ServerAddress = buffer.ReadString(255);
        ServerPort = buffer.ReadUnsignedShort();
        NextState = buffer.ReadVarInt();
    }

    public void Write(IByteBuffer buffer)
    {
        buffer.WriteVarInt((int)ProtocolVersion);
        buffer.WriteString(ServerAddress);
        buffer.WriteUnsignedShort(ServerPort);
        buffer.WriteVarInt(NextState);
    }

    public bool Handle(Connection connection)
    {
        if (NextState == 3) connection.IsTransfer = true;
        connection.State = NextState == 1 ? EnumConnectionState.Status : EnumConnectionState.Login;
        connection.Version = ProtocolVersion;
        return true;
    }
}
