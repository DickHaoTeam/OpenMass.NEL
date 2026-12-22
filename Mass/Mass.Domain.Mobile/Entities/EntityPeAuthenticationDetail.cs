using System.Text.Json.Serialization;

namespace Mass.Domain.Mobile.Entities;

public class EntityPeAuthenticationDetail
{
    [JsonPropertyName("app_channel")]
    public required string AppChannel { get; set; }

    [JsonPropertyName("app_ver")]
    public required string AppVersion { get; set; }

    [JsonPropertyName("core_num")]
    public string CoreNum { get; set; } = "4";

    [JsonPropertyName("cpu_digit")]
    public string CpuDigit { get; set; } = "64";

    [JsonPropertyName("cpu_hz")]
    public string CpuHz { get; set; } = "2865600";

    [JsonPropertyName("cpu_name")]
    public string CpuName { get; set; } = "Qualcomm Technologies, Inc MSM8998";

    [JsonPropertyName("device_height")]
    public string DeviceHeight { get; set; } = "1920";

    [JsonPropertyName("device_model")]
    public string DeviceModel { get; set; } = "VIVO V2324A";

    [JsonPropertyName("device_width")]
    public string DeviceWidth { get; set; } = "1080";

    [JsonPropertyName("disk")]
    public string Disk { get; set; } = string.Empty;

    [JsonPropertyName("emulator")]
    public int Emulator { get; set; }

    [JsonPropertyName("first_udid")]
    public required string FirstUniqueDeviceId { get; set; }

    [JsonPropertyName("is_guest")]
    public int IsGuest { get; set; }

    [JsonPropertyName("launcher_type")]
    public string LauncherType { get; set; } = "PE_C++";

    [JsonPropertyName("mac_addr")]
    public string MacAddress { get; set; } = "02:00:00:00:00:00";

    [JsonPropertyName("network")]
    public string Network { get; set; } = "mm_10086";

    [JsonPropertyName("os_name")]
    public string OsName { get; set; } = "android";

    [JsonPropertyName("os_ver")]
    public string OsVersion { get; set; } = "9";

    [JsonPropertyName("ram")]
    public string Ram { get; set; } = "4137398272";

    [JsonPropertyName("rom")]
    public string Rom { get; set; } = "29473492992";

    [JsonPropertyName("root")]
    public bool Root { get; set; }

    [JsonPropertyName("sdk_ver")]
    public required string SdkVersion { get; set; }

    [JsonPropertyName("start_type")]
    public string StartType { get; set; } = "default";

    [JsonPropertyName("udid")]
    public required string UniqueDeviceId { get; set; }
}
