using System.Text.Json.Serialization;
using Mass.Common.Extensions;

namespace Mass.Game.Launcher.Bedrock;

public class NeteaseData
{
    public static byte[] Mc163Data { get; } = "5F28F9E40D603A02282B387A157E245EB460C4D403E073842CB0AD41723AEDC94DDE1CBB0F6DF796B4928239393F64BFDB915F59B4B5E4F122205ED993D369E971FB82EDBB32D7FFC6B9617565E043F0A01DBAD89A694325F901F5226ECE473DB86D93323773C88CBC94953E585F75ED50748D59ECB51263C3EC4A120D224AD52915C17D9BD0B5933762E96C4CA9AFAD69DCE504CEEF78419C069D7E4BF61E6AECFF7E9C6A3BE483011ED47494B0039BADF22863883FEFCADD63D50BFC02CF55B0060CAA57883053355EDE0BCE6323A34A346A0D3424F29A3378000A6F391364EA25873568D7D21D30B558C8CB4A1173C69E5B0A8208E40C82A2D21DE276294953448C60EE7DF085F5FB657BBB0C4AA05EE0AB4878FF9A8365B90FB64453803C78C741BEA4AB6E0806CDD3430B756678B3B9F5903829C15FEF73E903471FD77A".HexToBytes();

    public static NeteaseData Mc163 { get; } = new NeteaseData
    {
        YyGameId = null,
        XmGameId = null,
        AppChannel = "netease",
        DebugLog = "",
        MPayDebug = null,
        NtAllYSdkPayHost = null,
        EnableLoadingBayLogin = null
    };

    public static byte[] McFeverData { get; } = "5F28F9E40D603A02282B387A157E245EB460C4D403E073842CB0AD41723AEDC94DDE1CBB0F6DF796B4928239393F64BFDB915F59B4B5E4F122205ED993D369E971FB82EDBB32D7FFC6B9617565E043F0A01DBAD89A694325F901F5226ECE473DB86D93323773C88CBC94953E585F75ED50748D59ECB51263C3EC4A120D224AD52915C17D9BD0B5933762E96C4CA9AFAD69DCE504CEEF78419C069D7E4BF61E6AECFF7E9C6A3BE483011ED47494B0039BADF22863883FEFCADD63D50BFC02CF55B0060CAA57883053355EDE0BCE6323A34A346A0D3424F29A3378000A6F391364DEE14B6469DD875D172A2810A567078F10750BD8D801ACF8D76A74EED68F73AAA090D456638CA26AE4BAB5523174937509DACDAA17E60243B289153BD17B776BBAEBD6741CF37746E847A19F21C529D2EA27E6F208D73AF7ADB30A0CEE79F0192F527C926222A9FCE904BB7A41DC9E274BCB47488964E90159EF744B4D3185E6B1042D741E1B4DC4F23735A291B25BB3187DCBE356FCB09B5E3DBB1FC02AE584B1E7E9B2F4211B141E8A2528F64799D58B07739A8515FE932474FF3E3DAE96195AB92591B16ED51F0DD149C90D4947DBEFCD631977DA90FF0CBEBA344B817B61".HexToBytes();

    public static NeteaseData McFever { get; } = new NeteaseData
    {
        YyGameId = "x19",
        XmGameId = "minecraft",
        AppChannel = "a50_sdk_cn",
        DebugLog = "0",
        MPayDebug = "0",
        NtAllYSdkPayHost = "",
        EnableLoadingBayLogin = "1"
    };

    [JsonPropertyName("JF_GAMEID")]
    public string JfGameId { get; set; } = "x19";

    [JsonPropertyName("UNISDK_JF_GAS3")]
    public string UniSdkJfGas3 { get; set; } = "1";

    [JsonPropertyName("UNISDK_JF_GAS3_URL")]
    public string UniSdkJfGas3Url { get; set; } = "https://mgbsdk.matrix.netease.com/x19/sdk/";

    [JsonPropertyName("JF_LOG_KEY")]
    public string JfLogKey { get; set; } = "3Cz7dGX2EYHORebBUBHwCZ7pltZ_4l-t";

    [JsonPropertyName("JF_PAY_LOG_URL")]
    public string JfLogUrl { get; set; } = "https://applog.matrix.netease.com/client/sdk/pay_log";

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("YY_GAMEID")]
    public required string? YyGameId { get; set; }

    [JsonPropertyName("XM_GAMEID")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public required string? XmGameId { get; set; }

    [JsonPropertyName("APP_CHANNEL")]
    public required string AppChannel { get; set; }

    [JsonPropertyName("COMPACT_URL")]
    public string CompactUrl { get; set; } = "";

    [JsonPropertyName("APPID")]
    public string AppId { get; set; } = "aecfrxodyqaaaajp-g-x19";

    [JsonPropertyName("DEBUG_LOG")]
    public required string DebugLog { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("MPAY_DEBUG")]
    public required string? MPayDebug { get; set; }

    [JsonPropertyName("NT_ALLYSDK_PAY_HOST")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public required string? NtAllYSdkPayHost { get; set; }

    [JsonPropertyName("ENABLE_LOADINGBAY_LOGIN")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public required string? EnableLoadingBayLogin { get; set; }
}
