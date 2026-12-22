using System;
using Mass.Application.Desktop.Security;
using Mass.Common.Extensions;

namespace Mass.Application.Desktop.Helpers;

public static class UuidHelper
{
    public static Skip32 UuidCodec { get; } = new Skip32("SaintSteve"u8.ToArray());

    public static uint GetUserId(string uuid)
    {
        if (!uint.TryParse(uuid, out var result))
        {
            if ((uuid = uuid.Replace("-", "")).Length != 32)
            {
                throw new ArgumentException("UUID长度必须为32字符");
            }
            return UuidCodec.Decrypt(BitConverter.ToUInt32(uuid.HexToBytes(), 12));
        }
        return result;
    }

    public static string GetUuid(string roleName, uint userId)
    {
        var array = roleName.Md5();
        Buffer.BlockCopy(BitConverter.GetBytes(UuidCodec.Encrypt(userId)), 0, array, 12, 4);
        array[6] = (byte)((array[6] & 0xF) | 0x40);
        array[8] = (byte)((array[8] & 0x3F) | 0x80);
        return array.ToHex(toUpper: true);
    }
}
