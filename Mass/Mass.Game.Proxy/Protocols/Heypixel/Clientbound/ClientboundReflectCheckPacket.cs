using System;
using MsgPack;

namespace Mass.Game.Proxy.Protocols.Heypixel.Clientbound;

public class ClientboundReflectCheckPacket(HeypixelProtocol protocol) : HeypixelPacket(protocol)
{
    public Guid Guid { get; set; }

    public long Timestamp { get; set; }

    public EnumReflectCheck CheckType { get; set; }

    public string? ReflectCheckAction { get; set; }

    public override void Read(Unpacker unpacker)
    {
        Guid = unpacker.ReadGuid();
        Timestamp = unpacker.ReadInt64();
        CheckType = (EnumReflectCheck)unpacker.ReadInt32();
        if (CheckType == EnumReflectCheck.ReflectCheck) ReflectCheckAction = unpacker.ReadString();
    }

    public override byte[] Decode(byte[] input)
    {
        if (Protocol.RegisterChannel) return HeypixelEncryption.Decrypt(Protocol.Hwid.ClientGuid.ToString(), input);
        return input;
    }

    public override void Handle()
    {
        if (CheckType != EnumReflectCheck.ReflectCheck)
        {
            var protocol = Protocol;
            protocol.ShowText("布吉岛请求" + CheckType switch
            {
                EnumReflectCheck.BlackModules =>
                    "获取Module列表\n§e§lMass 提醒您：§r§f如局内触发 VL 导致进入黑屋，退出并重新连接代理服务即可解决；如进服即进入黑屋，则需更换公网 IP（重启路由器或使用爱加速、UU 加速器等）后重新进服。",
                EnumReflectCheck.ReflectCheck => "执行反射检测",
                EnumReflectCheck.ClientInfo => "获取客户端信息",
                EnumReflectCheck.BlackClasses => "获取Class列表",
                _ => "执行未知的操作"
            });
        }
    }
}
