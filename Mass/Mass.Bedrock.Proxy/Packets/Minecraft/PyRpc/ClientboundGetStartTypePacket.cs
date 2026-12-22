using System.Collections.Generic;
using System.Text;
using Mass.Application.Mobile.Helpers;
using Mass.Bedrock.Proxy.Minecraft;
using Mass.Bedrock.Proxy.Network.Minecraft.Enums;
using Mass.Bedrock.Proxy.Network.Packet;
using Mass.Common.Extensions;

namespace Mass.Bedrock.Proxy.Packets.Minecraft.PyRpc;

[PyRpcPacket(EnumPacketDirection.Clientbound, "GetStartType")]
public class ClientboundGetStartTypePacket : PyRpcPacketBase
{
    public string Content { get; set; } = string.Empty;

    public override void Deserialize(List<object> payload)
    {
        Content = (string)payload[0];
    }

    public override void Serialize(List<object> payload)
    {
        payload.Add(Content);
    }

    public override bool Handle(Connection connection)
    {
        var text = Encoding.UTF8.GetString(HttpHelper.Decrypt(Content.HexToBytes()));
        var content = HttpHelper.Encrypt(connection.Proxy.Session.UserId + text).ToHex();
        connection.SendPacket(EnumPacketDirection.Serverbound, new ServerboundPyRpcPacket(new ServerboundSetStartTypePacket(content)));
        return true;
    }
}
