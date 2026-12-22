using System;
using Mass.Application.Services;
using MsgPack;

namespace Mass.Game.Proxy.Protocols.Heypixel.Serverbound;

public class ServerboundReflectCheckPacket(HeypixelProtocol protocol) : HeypixelPacket(protocol)
{
    public EnumReflectCheck CheckType { get; set; }

    public Guid Guid { get; set; }

    public long Timestamp { get; set; }

    public string? ReflectCheckAction { get; set; }

    public override void Write(Packer packer)
    {
        packer.WriteGuid(Protocol.Hwid.ClientGuid, true);
        packer.WriteByte((byte)CheckType);
        packer.WriteGuid(Guid, true);
        packer.WriteUInt64((ulong)Timestamp);
        switch (CheckType)
        {
            case EnumReflectCheck.BlackModules:
                packer.WriteInt32(0);
                packer.WriteInt32(0);
                packer.WriteArrayLength(0);
                break;
            case EnumReflectCheck.ClientInfo:
                {
                    var mods = Protocol.Hwid.Mods;
                    packer.WriteArrayLength(mods.Length);
                    var array = mods;
                    foreach (var heypixelMod in array)
                    {
                        packer.WriteString(heypixelMod.ModName);
                        packer.WriteString(heypixelMod.ModPath);
                        packer.WriteString(heypixelMod.ModHash);
                    }

                    packer.WriteString(Protocol.Hwid.McDownloadPath);
                    packer.WriteString(Protocol.Hwid.JavaPath);
                    packer.WriteArray(Protocol.Hwid.CpuInfo);
                    packer.WriteArray(Protocol.Hwid.MotherboardInfo);
                    packer.WriteArray(Protocol.Hwid.NetworkCardInfo);
                    packer.WriteArray(Protocol.Hwid.DiskInfo);
                    packer.WriteArray(Protocol.Hwid.UserListInfo);
                    packer.WriteDictionary(Protocol.Hwid.UserInfo);
                    var encryptMods = Protocol.Hwid.EncryptMods;
                    packer.WriteArrayLength(encryptMods.Length);
                    array = encryptMods;
                    foreach (var heypixelMod2 in array)
                    {
                        packer.WriteEncrypted(Protocol.Hwid.ClientGuid, heypixelMod2.ModPath);
                        packer.WriteEncrypted(Protocol.Hwid.ClientGuid, heypixelMod2.ModHash);
                    }

                    break;
                }
            case EnumReflectCheck.ReflectCheck:
                try
                {
                    var heypixelReflectCheckResult = MassService.Instance.ReflectCheck(ReflectCheckAction ?? string.Empty);
                    packer.WriteUInt32((uint)heypixelReflectCheckResult.HashCode);
                    packer.WriteEncrypted(Protocol.Hwid.ClientGuid, heypixelReflectCheckResult.Value);
                    break;
                }
                catch (Exception exception)
                {
                    GameProxy.Logger.Error(exception, "Failed to perform reflection check.");
                    break;
                }
            case EnumReflectCheck.BlackClasses:
                packer.WriteInt32(-1);
                packer.WriteInt32(0);
                packer.WriteArrayLength(0);
                break;
        }
    }

    public override byte[] Encode(byte[] data)
    {
        if (!Protocol.RegisterChannel) return data;
        return HeypixelEncryption.Mix(HeypixelEncryption.Encrypt(Protocol.Hwid.ClientGuid.ToString(), data),
            Protocol.Hwid.ClientGuid);
    }
}
