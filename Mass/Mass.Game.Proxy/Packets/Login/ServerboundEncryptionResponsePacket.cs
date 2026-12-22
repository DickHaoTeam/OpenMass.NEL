using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Minecraft;
using Mass.Game.Proxy.Network;
using Mass.Game.Proxy.Network.Interface;
using Mass.Game.Proxy.Network.Packet;

namespace Mass.Game.Proxy.Packets.Login;

[PacketAllVersion(1)]
[Packet(EnumConnectionState.Login, EnumPacketDirection.Serverbound)]
public class ServerboundEncryptionResponsePacket(EnumProtocolVersion version)
    : IPacket, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public ServerboundEncryptionResponsePacket(EnumProtocolVersion version, byte[] sharedSecret, byte[] verifyToken)
        : this(version)
    {
        SharedSecret = sharedSecret;
        VerifyToken = verifyToken;
    }

    public byte[] SharedSecret { get; set; } = [];

    public byte[] VerifyToken { get; set; } = [];

    public void Read(IByteBuffer buffer)
    {
        SharedSecret = buffer.ReadAsBytes(version);
        VerifyToken = buffer.ReadAsBytes(version);
    }

    public void Write(IByteBuffer buffer)
    {
        buffer.WriteAsBytes(SharedSecret, version);
        buffer.WriteAsBytes(VerifyToken, version);
    }

    public bool Handle(Connection connection)
        => false;
}
