using System.Text.Json.Serialization;

namespace Mass.Domain.Entities.Netease;

public class EntityMgbSdk
{
    [JsonPropertyName("code")] public int Code { get; set; }

    [JsonPropertyName("subcode")] public int SubCode { get; set; }

    [JsonPropertyName("status")] public string? Status { get; set; }

    [JsonPropertyName("msg")] public string? Message { get; set; }

    [JsonPropertyName("aid")] public uint Aid { get; set; }

    [JsonPropertyName("sdkuid")] public string SdkUid { get; set; } = string.Empty;

    public string Reason
    {
        get
        {
            var text = Message;
            if (text == null)
                text = Status switch
                {
                    "token expired" => "Cookies已过期",
                    null => "未知原因",
                    "account blocked" => "账号已被冻结",
                    "login abnormally" => "异常登录",
                    "aid login limit" => "4399渠道已停止新用户登录",
                    _ => Status
                };
            return text;
        }
    }
}
