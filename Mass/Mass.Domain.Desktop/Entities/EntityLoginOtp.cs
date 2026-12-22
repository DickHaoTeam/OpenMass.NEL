using System.Text.Json.Serialization;

namespace Mass.Domain.Desktop.Entities;

public class EntityLoginOtp
{
    [JsonPropertyName("otp")]
    private int Otp { get; set; }

    [JsonPropertyName("otp_token")]
    public string OtpToken { get; set; } = string.Empty;

    [JsonPropertyName("aid")]
    public int Aid { get; set; }

    [JsonPropertyName("lock_time")]
    public long LockTime { get; set; }

    [JsonPropertyName("open_otp")]
    public int OpenOtp { get; set; }
}
