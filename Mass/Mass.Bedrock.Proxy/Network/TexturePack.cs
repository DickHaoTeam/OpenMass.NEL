using System;

namespace Mass.Bedrock.Proxy.Network;

public class TexturePack
{
    public Guid Uuid { get; set; }

    public string Version { get; set; } = string.Empty;

    public ulong Size { get; set; }

    public string ContentKey { get; set; } = string.Empty;

    public string SubPackName { get; set; } = string.Empty;

    public string ContentIdentity { get; set; } = string.Empty;

    public bool HasScripts { get; set; }

    public bool AddonPack { get; set; }

    public bool RtxEnabled { get; set; }

    public string CdnUrl { get; set; } = string.Empty;
}
