using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Mass.Bedrock.Proxy.Network.Minecraft.Entities;

public class ClientPayload
{
    [JsonPropertyName("AnimatedImageData")]
    public List<AnimatedImageData> AnimatedImageData { get; set; } = [];

    [JsonPropertyName("ArmSize")]
    public string ArmSize { get; set; } = "wide";

    [JsonPropertyName("CapeData")]
    public string CapeData { get; set; } = string.Empty;

    [JsonPropertyName("CapeId")]
    public string CapeId { get; set; } = string.Empty;

    [JsonPropertyName("CapeImageHeight")]
    public int CapeImageHeight { get; set; }

    [JsonPropertyName("CapeImageWidth")]
    public int CapeImageWidth { get; set; }

    [JsonPropertyName("CapeOnClassicSkin")]
    public bool CapeOnClassicSkin { get; set; }

    [JsonPropertyName("ClientRandomId")]
    public long ClientRandomId { get; set; }

    [JsonPropertyName("CompatibleWithClientSideChunkGen")]
    public bool CompatibleWithClientSideChunkGen { get; set; } = true;

    [JsonPropertyName("CurrentInputMode")]
    public int CurrentInputMode { get; set; } = 1;

    [JsonPropertyName("DefaultInputMode")]
    public int DefaultInputMode { get; set; } = 1;

    [JsonPropertyName("DeviceId")]
    public string DeviceId { get; set; } = string.Empty;

    [JsonPropertyName("DeviceModel")]
    public string DeviceModel { get; set; } = string.Empty;

    [JsonPropertyName("DeviceOS")]
    public DeviceOs DeviceOs { get; set; } = DeviceOs.DeviceAndroid;

    [JsonPropertyName("GameVersion")]
    public string GameVersion { get; set; } = "1.20.51";

    [JsonPropertyName("GrowthLevel")]
    public int GrowthLevel { get; set; } = -1;

    [JsonPropertyName("IsEditorMode")]
    public bool IsEditorMode { get; set; }

    [JsonPropertyName("LanguageCode")]
    public string LanguageCode { get; set; } = "en_US";

    [JsonPropertyName("OverrideSkin")]
    public bool OverrideSkin { get; set; }

    [JsonPropertyName("PersonaPieces")]
    public List<PersonaPiece> PersonaPieces { get; set; } = [];

    [JsonPropertyName("PersonaSkin")]
    public bool PersonaSkin { get; set; }

    [JsonPropertyName("PieceTintColors")]
    public List<PieceTintColor> PieceTintColors { get; set; } = [];

    [JsonPropertyName("PlatformOfflineId")]
    public string PlatformOfflineId { get; set; } = string.Empty;

    [JsonPropertyName("PlatformOnlineId")]
    public string PlatformOnlineId { get; set; } = string.Empty;

    [JsonPropertyName("PlayFabId")]
    public string PlayFabId { get; set; } = string.Empty;

    [JsonPropertyName("PremiumSkin")]
    public bool PremiumSkin { get; set; }

    [JsonPropertyName("SelfSignedId")]
    public string SelfSignedId { get; set; } = string.Empty;

    [JsonPropertyName("ServerAddress")]
    public string ServerAddress { get; set; } = string.Empty;

    [JsonPropertyName("SkinAnimationData")]
    public string SkinAnimationData { get; set; } = string.Empty;

    [JsonPropertyName("SkinColor")]
    public string SkinColor { get; set; } = string.Empty;

    [JsonPropertyName("SkinData")]
    public string SkinData { get; set; } = string.Empty;

    [JsonPropertyName("SkinGeometryData")]
    public string SkinGeometryData { get; set; } = string.Empty;

    [JsonPropertyName("SkinGeometryDataEngineVersion")]
    public string SkinGeometryDataEngineVersion { get; set; } = string.Empty;

    [JsonPropertyName("SkinIID")]
    public string SkinIID { get; set; } = string.Empty;

    [JsonPropertyName("SkinId")]
    public string SkinId { get; set; } = string.Empty;

    [JsonPropertyName("SkinImageHeight")]
    public int SkinImageHeight { get; set; } = 64;

    [JsonPropertyName("SkinImageWidth")]
    public int SkinImageWidth { get; set; } = 64;

    [JsonPropertyName("SkinResourcePatch")]
    public string SkinResourcePatch { get; set; } = string.Empty;

    [JsonPropertyName("ThirdPartyName")]
    public string ThirdPartyName { get; set; } = string.Empty;

    [JsonPropertyName("ThirdPartyNameOnly")]
    public bool ThirdPartyNameOnly { get; set; }

    [JsonPropertyName("TrustedSkin")]
    public bool TrustedSkin { get; set; } = true;

    [JsonPropertyName("UIProfile")]
    public int UIProfile { get; set; }
}
