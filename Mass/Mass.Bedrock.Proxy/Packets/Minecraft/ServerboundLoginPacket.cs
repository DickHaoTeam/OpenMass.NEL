using System;
using System.IO;
using System.Linq;
using System.Text;
using DotNetty.Buffers;
using Mass.Application.Mobile;
using Mass.Application.Models;
using Mass.Bedrock.Proxy.Minecraft;
using Mass.Bedrock.Proxy.Network;
using Mass.Bedrock.Proxy.Network.Minecraft.Entities;
using Mass.Bedrock.Proxy.Network.Minecraft.Enums;
using Mass.Bedrock.Proxy.Network.Packet;
using Mass.Common.Helpers;
using Mass.Domain.Desktop.ValueObjects;
using Mass.Domain.Mobile.Entities;
using Mass.Domain.Mobile.Entities.Game;

namespace Mass.Bedrock.Proxy.Packets.Minecraft;

[Packet(EnumPacketDirection.Serverbound, 1u)]
public class ServerboundLoginPacket : PacketBase
{
    public int ProtocolVersion { get; set; }

    public string ChainData { get; set; } = string.Empty;

    public string ClientData { get; set; } = string.Empty;

    public override void Read(IByteBuffer buffer)
    {
        ProtocolVersion = buffer.ReadInt();
        buffer.ReadUnsignedVarInt32();
        ChainData = buffer.ReadString(buffer.ReadIntLE(), Encoding.UTF8);
        ClientData = buffer.ReadString(buffer.ReadIntLE(), Encoding.UTF8);
    }

    public override void Write(IByteBuffer buffer)
    {
        var bytes = Encoding.UTF8.GetBytes(ChainData);
        var bytes2 = Encoding.UTF8.GetBytes(ClientData);
        buffer.WriteInt(ProtocolVersion);
        buffer.WriteUnsignedVarInt32((uint)(bytes.Length + bytes2.Length + 8));
        buffer.WriteIntLE(bytes.Length);
        buffer.WriteBytes(bytes);
        buffer.WriteIntLE(bytes2.Length);
        buffer.WriteBytes(bytes2);
    }

    public override bool Handle(Connection connection)
    {
        EntityPatchInfo patchInfo = connection.Proxy.PatchInfo;
        BedrockProxy.Logger.Debug("Protocol Version: {Number}", ProtocolVersion);
        BedrockProxy.Logger.Debug("Attempting to log in to authentication service.");
        BedrockProxy proxy = connection.Proxy;
        MobileSession session = proxy.Session;
        var chainData = JsonHelper.Deserialize<ChainData>(ChainData) ?? throw new InvalidDataException("Invalid chain data.");
        var entityAuthentication = JsonHelper.Deserialize<EntityAuthentication>(chainData.Certificate) ?? throw new InvalidDataException("Invalid authentication certificate.");
        var jwt = Jwt<AlgorithmHeader, ChainPayload>.Parse(entityAuthentication.Chain.First());
        connection.ClientX5U = jwt.Header.X5U;
        jwt.Header.X5U = connection.EcDsa.ExportSubjectPublicKeyInfo();
        jwt.Payload.IdentityPublicKey = "MHYwEAYHKoZIzj0CAQYFK4EEACIDYgAEEsmU+IF/XeAF3yiqJ7Ko36btx6JtdB26wV9Eyw4AYR/nmesznkfXxwQ4B0NkSnGIZccbb2f3nFUYughKSoAcNHx+lQm8F9h9RwhrNgeN907z06LUA2AqWcwqasxyaU0E";
        NeteaseMobile instance = NeteaseMobile.Instance;
        var userId = session.UserId;
        var token = session.Token;
        var sidSuffix = connection.Proxy.GameType switch
        {
            EnumGameType.NetGame => "NetworkGame",
            EnumGameType.ServerGame => "RentalGame",
            _ => throw new System.Runtime.CompilerServices.SwitchExpressionException(connection.Proxy.GameType)
        };
        var entityAuthenticationDto = new EntityAuthenticationDto
        {
            Bit = "64",
            EngineVersion = patchInfo.EngineVersion,
            NeteaseSid = proxy.GameId + ":" + sidSuffix,
            OsName = patchInfo.Name,
            PatchVersion = patchInfo.PatchVersion,
            UserId = uint.Parse(session.UserId),
            DisplayName = proxy.Name,
            ClientKey = Convert.ToBase64String(connection.EcDsa.ExportSubjectPublicKeyInfo())
        };
        entityAuthentication = instance.AuthenticationV2Async(userId, token, entityAuthenticationDto).GetAwaiter().GetResult();
        entityAuthentication.Chain.Insert(0, Jwt.Resign(connection.EcDsa, jwt.ToString()));
        chainData.AuthenticationType = 0;
        chainData.Certificate = JsonHelper.Serialize(entityAuthentication) + "\n";
        chainData.Token = "";
        ChainData = JsonHelper.Serialize(chainData) + "\n";
        var jwt2 = Jwt<AlgorithmHeader, ClientPayload>.Parse(ClientData);
        jwt2.Header.X5U = connection.EcDsa.ExportSubjectPublicKeyInfo();
        jwt2.Payload.ClientRandomId = ((long)Random.Shared.Next() << 32) | (uint)Random.Shared.Next();
        jwt2.Payload.DeviceId = Guid.NewGuid().ToString();
        jwt2.Payload.DeviceModel = patchInfo.Model;
        jwt2.Payload.DeviceOs = (DeviceOs)patchInfo.Os;
        jwt2.Payload.GameVersion = connection.ProtocolVersion.ToString().Replace("V_", "").Replace("_", ".");
        jwt2.Payload.LanguageCode = "zh_CN";
        jwt2.Payload.SelfSignedId = Guid.NewGuid().ToString();
        jwt2.Payload.SkinGeometryDataEngineVersion = "MC4wLjA=";
        jwt2.Payload.CapeId = "-1";
        jwt2.Payload.SkinIID = "-1";
        jwt2.Payload.ServerAddress = connection.ServerEndPoint.ToString();
        jwt2.Payload.ThirdPartyName = proxy.Name;
        ClientData = Jwt.Resign(connection.EcDsa, jwt2.ToString());
        return false;
    }
}
