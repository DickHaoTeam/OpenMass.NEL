using DotNetty.Buffers;
using Mass.Application.Models;
using Mass.Bedrock.Proxy.Minecraft;
using Mass.Bedrock.Proxy.Network;
using Mass.Bedrock.Proxy.Network.Minecraft;
using Mass.Bedrock.Proxy.Network.Minecraft.Entities;
using Mass.Bedrock.Proxy.Network.Minecraft.Enums;
using Mass.Bedrock.Proxy.Network.Packet;

namespace Mass.Bedrock.Proxy.Packets.Minecraft;

[Packet(EnumPacketDirection.Clientbound, 3u)]
public class ClientboundHandshakePacket : PacketBase
{
    public string JwtData { get; set; } = string.Empty;

    private byte[] ServerSessionKey { get; set; } = [];

    private byte[] ClientSessionKey { get; set; } = [];

    public override void Read(IByteBuffer buffer)
    {
        JwtData = buffer.ReadString();
    }

    public override void Write(IByteBuffer buffer)
    {
        buffer.WriteString(JwtData);
    }

    public override bool Handle(Connection connection)
    {
        var jwt = Jwt<AlgorithmHeader, SaltPayload>.Parse(JwtData);
        ServerSessionKey = connection.EcDsa.ComputeSharedSecret(jwt.Header.X5U, jwt.Payload.Salt);
        ClientSessionKey = connection.EcDsa.ComputeSharedSecret(connection.ClientX5U, connection.ClientSalt);
        jwt.Header.X5U = connection.EcDsa.ExportSubjectPublicKeyInfo();
        jwt.Payload.Salt = connection.ClientSalt;
        JwtData = Jwt.Resign(connection.EcDsa, jwt.ToString());
        return false;
    }

    public override void After(Connection connection)
    {
        connection.EnableServerEncryption(ServerSessionKey);
        connection.EnableClientEncryption(ClientSessionKey);
    }
}
