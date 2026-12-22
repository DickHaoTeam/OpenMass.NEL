using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Mass.Application.Models;
using Mass.Common.Helpers;
using Mass.Domain.Mobile.Entities.Game;

namespace Mass.Application.Mobile.Helpers;

public static class ModHelper
{
    private static byte[] GetDecryptionKey(string deviceId, byte[] key, string userId)
    {
        var s = "TG8hVJD3Lt1r86Cv" + userId + deviceId;
        var bytes = Encoding.UTF8.GetBytes(s);
        var length = key.Length;
        for (var i = bytes.Length - 1; i >= 0; i--)
        {
            key[i % length] ^= bytes[i];
        }
        return key;
    }

    private static byte[] DecryptModJson(byte[] input, byte[] key, string uuid)
    {
        if (Encoding.ASCII.GetString([.. input.Skip(4).Take(36)]) != uuid)
        {
            return input;
        }
        byte[] payload = [.. input.Skip(64)];
        using var aes = Aes.Create();
        aes.Key = key;
        aes.IV = key;
        aes.Mode = CipherMode.CFB;
        aes.Padding = PaddingMode.None;
        return aes.CreateDecryptor().TransformFinalBlock(payload, 0, payload.Length);
    }

    public static async Task DecryptModDirectory(MobileSession session, string itemId, string path)
    {
        var randomKey = RandomHelper.GetString(32, "0123456789abcdef");
        Jwt<EntityEncryptionKeyHeader, EntityEncryptionKeyPayload> jwt = await NeteaseMobile.Instance.GetEncryptionKeyAsync(session.UserId, session.Token, new EntityGetEncryptionKeyDto
        {
            DeviceId = randomKey,
            ItemId = itemId
        });
        var decryptionKey = GetDecryptionKey(randomKey, jwt.Payload.ContentKey, session.UserId);
        await DecryptModDirectory(path, decryptionKey, jwt.Payload.ContentUuid);
    }

    private static async Task DecryptModDirectory(string path, byte[] key, string uuid)
    {
        foreach (var file in Directory.GetFiles(path, "*", SearchOption.AllDirectories))
        {
            var content = DecryptModJson(await File.ReadAllBytesAsync(file), key, uuid);
            await FileHelper.WriteAllBytesAsync(file, content);
        }
        string[] archives =
        [
            .. Directory.GetFiles(path, "*.mczip", SearchOption.AllDirectories),
            .. Directory.GetFiles(path, "*.mergedmcs", SearchOption.AllDirectories),
        ];
        foreach (var archive in archives)
        {
            ZipFile.ExtractToDirectory(archive, Path.GetDirectoryName(archive[..^10])!);
            FileHelper.Delete(archive);
        }
    }
}
