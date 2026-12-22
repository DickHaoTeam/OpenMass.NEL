using System.Text.Json.Serialization;

namespace Mass.Domain.Mobile.Entities.Com4399;

public class EntityCom4399OAuth
{
    [JsonPropertyName("login_url")]
    public string LoginUrl { get; set; } = string.Empty;

    [JsonPropertyName("login_url_backup")]
    public string LoginUrlBackup { get; set; } = string.Empty;

    [JsonPropertyName("login_url_phone")]
    public string PhoneLoginUrl { get; set; } = string.Empty;

    [JsonPropertyName("login_url_backup_phone")]
    public string PhoneBackupLoginUrl { get; set; } = string.Empty;
}
