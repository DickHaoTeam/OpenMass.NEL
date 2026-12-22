using System.IO;
using System.Text;
using DotNetty.Buffers;
using Mass.Application.Event;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Extensions;
using Mass.Game.Proxy.Minecraft;
using Mass.Game.Proxy.Minecraft.Events;
using Mass.Game.Proxy.Minecraft.Events.Login;
using Mass.Game.Proxy.Network;
using Mass.Game.Proxy.Network.Component.Chat;
using Mass.Game.Proxy.Network.Interface;
using Mass.Game.Proxy.Network.Packet;
using Org.BouncyCastle.Asn1.X509;
using Org.BouncyCastle.Crypto;
using Org.BouncyCastle.Crypto.Encodings;
using Org.BouncyCastle.Crypto.Engines;
using Org.BouncyCastle.Security;

namespace Mass.Game.Proxy.Packets.Login;

[Packet(EnumConnectionState.Login, EnumPacketDirection.Clientbound)]
[PacketAllVersion(1)]
public class ClientboundEncryptionRequestPacket(EnumProtocolVersion version)
    : IPacket, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public string ServerId { get; set; } = string.Empty;

    public byte[] PublicKey { get; set; } = [];

    public byte[] VerifyToken { get; set; } = [];

    public bool ShouldAuthenticate { get; set; }

    public void Read(IByteBuffer buffer)
    {
        ServerId = buffer.ReadString(20);
        PublicKey = buffer.ReadAsBytes(version);
        VerifyToken = buffer.ReadAsBytes(version);
        if (version >= EnumProtocolVersion.V1206) ShouldAuthenticate = buffer.ReadBoolean();
    }

    public void Write(IByteBuffer buffer)
    {
        buffer.WriteString(ServerId);
        buffer.WriteAsBytes(PublicKey, version);
        buffer.WriteAsBytes(VerifyToken, version);
        if (version >= EnumProtocolVersion.V1206) buffer.WriteBoolean(ShouldAuthenticate);
    }

    public bool Handle(Connection connection)
    {
        CipherKeyGenerator cipherKeyGenerator = new();
        cipherKeyGenerator.Init(new KeyGenerationParameters(new SecureRandom(), 128));
        var instance = SubjectPublicKeyInfo.GetInstance(PublicKey);
        var secretKey = cipherKeyGenerator.GenerateKey();
        using var memoryStream = new MemoryStream(20);
        var bytes = Encoding.GetEncoding("ISO-8859-1").GetBytes(ServerId);
        memoryStream.Write(bytes, 0, bytes.Length);
        memoryStream.Write(secretKey, 0, secretKey.Length);
        bytes = PublicKey;
        memoryStream.Write(bytes, 0, bytes.Length);
        memoryStream.Position = 0L;
        var serverIdHash = memoryStream.ToArray().Sha1AsBigInteger();
        var proxy = connection.Proxy;
        var session = proxy.Session;
        var @event = new EventAuthentication(connection.Minecraft, session.UserId, session.Token, proxy.GameId,
            proxy.GameType, proxy.GameVersion, proxy.ModHashList, serverIdHash);
        EventBus.Instance.CallBack(@event);
        if (!@event.IsCanceled())
        {
            if (!EventBus.Instance.CallBack(new EventInitializeProtocol(connection.Minecraft)))
            {
                var pkcs1Encoding = new Pkcs1Encoding(new RsaEngine());
                pkcs1Encoding.Init(true, PublicKeyFactory.CreateKey(instance));
                var sharedSecret = pkcs1Encoding.ProcessBlock(secretKey, 0, secretKey.Length);
                var verifyToken = pkcs1Encoding.ProcessBlock(VerifyToken, 0, VerifyToken.Length);
                connection.SendPacket(EnumPacketDirection.Serverbound,
                    new ServerboundEncryptionResponsePacket(version, sharedSecret, verifyToken)).ContinueWith(channel =>
                {
                    if (channel.IsCompletedSuccessfully && @event.NeedEncryption)
                        connection.SetEncryptionKey(secretKey);
                });
                return true;
            }

            return true;
        }

        connection.Minecraft.Disconnect(TextComponent.Create().Text("§l§4" + @event.FailedReason?.Message).Build());
        return true;
    }
}
