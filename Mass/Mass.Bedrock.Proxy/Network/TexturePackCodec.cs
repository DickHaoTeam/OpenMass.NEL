using System;
using DotNetty.Buffers;

namespace Mass.Bedrock.Proxy.Network;

public static class TexturePackCodec
{
    public static TexturePack ReadTexturePack(this IByteBuffer buffer)
    {
        Guid uuid = buffer.ReadUuid();
        var version = buffer.ReadString();
        var size = (ulong)buffer.ReadLongLE();
        var contentKey = buffer.ReadString();
        var subPackName = buffer.ReadString();
        var contentIdentity = buffer.ReadString();
        var hasScripts = buffer.ReadBoolean();
        var addonPack = buffer.ReadBoolean();
        var rtxEnabled = buffer.ReadBoolean();
        var cdnUrl = buffer.ReadString();
        return new TexturePack
        {
            Uuid = uuid,
            Version = version,
            Size = size,
            ContentKey = contentKey,
            SubPackName = subPackName,
            ContentIdentity = contentIdentity,
            HasScripts = hasScripts,
            AddonPack = addonPack,
            RtxEnabled = rtxEnabled,
            CdnUrl = cdnUrl
        };
    }

    public static void WriteTexturePack(this IByteBuffer buffer, TexturePack texturePack)
    {
        buffer.WriteUuid(texturePack.Uuid);
        buffer.WriteString(texturePack.Version);
        buffer.WriteLongLE((long)texturePack.Size);
        buffer.WriteString(texturePack.ContentKey);
        buffer.WriteString(texturePack.SubPackName);
        buffer.WriteString(texturePack.ContentIdentity);
        buffer.WriteBoolean(texturePack.HasScripts);
        buffer.WriteBoolean(texturePack.AddonPack);
        buffer.WriteBoolean(texturePack.RtxEnabled);
        buffer.WriteString(texturePack.CdnUrl);
    }
}
